// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Directories;

/// <summary>
/// Compares the users that have signed in with their directory: copies what changed, disables the ones that are gone and
/// enables them again if they come back. It creates nobody.
/// </summary>
public sealed class DirectorySync(IIdPDatabase db, DirectoryConnector connector, IServiceScopeFactory scopes, TimeProvider time, ILogger<DirectorySync> logger)
{
    /// <summary>Runs it now, and stores how it ended.</summary>
    public async Task<DirectorySyncDocument> RunAsync(DirectoryDocument directory, CancellationToken cancellationToken)
    {
        var sync = new DirectorySyncDocument { Alias = directory.Alias, StartedAt = time.GetUtcNow().UtcDateTime };
        await SaveAsync(sync, cancellationToken);
        try
        {
            await CompareAsync(directory, sync, cancellationToken);
        }
        catch (LdapException ex)
        {
            logger.LogError(ex, "The users of the directory {Directory} could not be compared", directory.Alias);
            sync.Error = ex.Message;
        }

        sync.FinishedAt = time.GetUtcNow().UtcDateTime;
        await SaveAsync(sync, cancellationToken);
        return sync;
    }

    private async Task CompareAsync(DirectoryDocument directory, DirectorySyncDocument sync, CancellationToken cancellationToken)
    {
        var alias = directory.Alias;
        var linked = (await db.Users.ListAsync(all => all.Where(u => u.Directory == alias), cancellationToken))
            .Where(u => u.DirectoryId != null)
            .GroupBy(u => u.DirectoryId!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        if (linked.Count == 0)
        {
            return;
        }

        await using var client = await connector.ConnectAsync(directory, cancellationToken);
        var entries = new Dictionary<string, LdapEntry>(StringComparer.Ordinal);
        var any = false;
        await foreach (var entry in DirectoryConnector.ListAsync(client, directory, cancellationToken))
        {
            if (DirectoryConnector.IdOf(directory, entry) is { } id)
            {
                any = true;
                if (linked.ContainsKey(id))
                {
                    entries[id] = entry;
                }
            }
        }

        if (!any)
        {
            // More likely a change in the configuration or in the permissions than a directory without users.
            sync.Error = "The search found no users, so nobody was disabled. Check the base, the filter and the permissions.";
            return;
        }

        var errors = new List<string>();
        foreach (var (id, copy) in linked)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var scope = scopes.CreateScope();
            var error = entries.TryGetValue(id, out var entry)
                ? await UpdateAsync(scope.ServiceProvider, client, directory, entry, copy, sync, cancellationToken)
                : await DisableAsync(scope.ServiceProvider, directory, copy, sync);
            if (error != null)
            {
                errors.Add($"{copy.UserName}: {error}");
            }
        }

        if (errors.Count > 0)
        {
            sync.Error = string.Join(" ", errors.Take(10)) + (errors.Count > 10 ? $" And {errors.Count - 10} more." : string.Empty);
        }
    }

    private static async Task<string?> UpdateAsync(IServiceProvider services, LdapClient client, DirectoryDocument directory, LdapEntry entry, IdPUser copy, DirectorySyncDocument sync, CancellationToken cancellationToken)
    {
        var groups = await services.GetRequiredService<DirectoryUsers>().GroupsAsync(client, directory, entry, cancellationToken);
        if (!DirectoryUserMapping.Apply(directory, entry, groups, copy))
        {
            return null;
        }

        // The copy was read at the start: the change goes on the user as it is now.
        var users = services.GetRequiredService<UserManager<IdPUser>>();
        var user = await users.FindByIdAsync(copy.Id);
        if (user == null || !DirectoryUserMapping.Apply(directory, entry, groups, user))
        {
            return null;
        }

        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return string.Join(" ", result.Errors.Select(e => e.Description));
        }

        sync.Updated++;
        return null;
    }

    private static async Task<string?> DisableAsync(IServiceProvider services, DirectoryDocument directory, IdPUser copy, DirectorySyncDocument sync)
    {
        var users = services.GetRequiredService<UserManager<IdPUser>>();
        var user = copy.Enabled ? await users.FindByIdAsync(copy.Id) : null;
        if (user is not { Enabled: true })
        {
            return null;
        }

        user.Enabled = false;
        user.DisabledByDirectory = true;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return string.Join(" ", result.Errors.Select(e => e.Description));
        }

        // Sessions end at once; tokens stop at the next refresh.
        await users.UpdateSecurityStampAsync(user);
        await services.GetRequiredService<IEventService>().RaiseAsync(new AuditEvent("User disabled", user.Id, user.UserName, null, $"No longer in the directory {directory.Alias}"));
        sync.Disabled++;
        return null;
    }

    private async Task SaveAsync(DirectorySyncDocument sync, CancellationToken cancellationToken)
    {
        var alias = sync.Alias;
        if (!await db.DirectorySyncs.AnyAsync(s => s.Alias == alias, cancellationToken))
        {
            try
            {
                await db.DirectorySyncs.InsertAsync(sync, cancellationToken);
                return;
            }
            catch (DuplicateKeyException)
            {
                // Another instance was first.
            }
        }

        await db.DirectorySyncs.ReplaceAsync(sync, cancellationToken);
    }
}
