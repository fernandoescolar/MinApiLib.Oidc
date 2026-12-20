// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Directories;

/// <summary>The sign-in of the users of the directories. The directory checks the password, and the account here is a copy without it.</summary>
public sealed class DirectoryUsers(
    IIdPDatabase db,
    UserManager<IdPUser> users,
    DirectoryAttempts attempts,
    DirectoryConnector connector,
    IEventService events,
    ILogger<DirectoryUsers> logger)
{
    /// <summary>Looks for somebody without an account here in the directories, in their order, and creates the account.</summary>
    public async Task<DirectoryResult> SignInFirstTimeAsync(string name, string password, CancellationToken cancellationToken)
    {
        var directories = await db.Directories.ListAsync(all => all.Where(d => d.Enabled).OrderBy(d => d.Order).ThenBy(d => d.Alias), cancellationToken);
        foreach (var directory in directories)
        {
            try
            {
                await using var client = await connector.ConnectAsync(directory, cancellationToken);
                var entry = await DirectoryConnector.FindByNameAsync(client, directory, name, cancellationToken);
                if (entry == null)
                {
                    continue;
                }

                var id = DirectoryConnector.IdOf(directory, entry)
                    ?? throw new LdapException(LdapResultCode.NoSuchAttribute, $"{entry.Dn} has no {directory.IdAttribute}.");
                if (await FindLinkedAsync(directory, id, cancellationToken) is { } known)
                {
                    // It has another name here: the one it had, or its e-mail was typed.
                    return new DirectoryResult(DirectoryOutcome.KnownUser, known);
                }

                if (attempts.IsLocked(directory.Alias, id))
                {
                    return new DirectoryResult(DirectoryOutcome.TooManyAttempts);
                }

                var groups = await GroupsAsync(client, directory, entry, cancellationToken);
                if (!await BindAsync(client, entry, password, cancellationToken))
                {
                    attempts.Fail(directory.Alias, id);
                    return new DirectoryResult(DirectoryOutcome.WrongPassword);
                }

                return await CreateAsync(directory, entry, id, groups, cancellationToken);
            }
            catch (LdapException ex)
            {
                // The next directory is not asked: somebody there with the same name would take the place of this user.
                logger.LogError(ex, "The directory {Directory} could not be asked", directory.Alias);
                return new DirectoryResult(DirectoryOutcome.Unavailable);
            }
        }

        return new DirectoryResult(DirectoryOutcome.NotFound);
    }

    /// <summary>Checks the password of a user with its directory, and copies what has changed there.</summary>
    public async Task<DirectoryOutcome> SignInAsync(IdPUser user, string password, CancellationToken cancellationToken)
    {
        var alias = user.Directory;
        var directory = await db.Directories.FindAsync(d => d.Alias == alias, cancellationToken);
        if (directory is not { Enabled: true } || user.DirectoryId == null)
        {
            logger.LogWarning("{UserName} cannot sign in: the directory {Directory} is disabled or was deleted", user.UserName, alias);
            return DirectoryOutcome.Unavailable;
        }

        try
        {
            await using var client = await connector.ConnectAsync(directory, cancellationToken);
            var entry = await DirectoryConnector.FindByIdAsync(client, directory, user.DirectoryId, cancellationToken);
            if (entry == null)
            {
                return DirectoryOutcome.WrongPassword;
            }

            var groups = await GroupsAsync(client, directory, entry, cancellationToken);
            if (!await BindAsync(client, entry, password, cancellationToken))
            {
                return DirectoryOutcome.WrongPassword;
            }

            if (DirectoryUserMapping.Apply(directory, entry, groups, user))
            {
                var result = await users.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    LogRefused(directory, entry, result);
                    return DirectoryOutcome.Refused;
                }
            }

            return DirectoryOutcome.Success;
        }
        catch (LdapException ex)
        {
            logger.LogError(ex, "The directory {Directory} could not be asked", directory.Alias);
            return DirectoryOutcome.Unavailable;
        }
    }

    /// <summary>The groups here that the directory gives to a user and still exist.</summary>
    public async Task<List<string>> GroupsAsync(LdapClient client, DirectoryDocument directory, LdapEntry entry, CancellationToken cancellationToken)
    {
        var ids = await DirectoryConnector.GroupsOfAsync(client, directory, entry, cancellationToken);
        return ids.Count == 0 ? [] : await db.Groups.ListAsync(all => all.Where(g => ids.Contains(g.Id)).Select(g => g.Id), cancellationToken);
    }

    // The connection is the one of the user from here on, so the searches go before.
    private static async Task<bool> BindAsync(LdapClient client, LdapEntry entry, string password, CancellationToken cancellationToken)
    {
        try
        {
            await client.BindAsync(entry.Dn, password, cancellationToken);
            return true;
        }
        catch (LdapException ex) when (ex.ResultCode is LdapResultCode.InvalidCredentials or LdapResultCode.InappropriateAuthentication
            or LdapResultCode.InsufficientAccessRights or LdapResultCode.UnwillingToPerform)
        {
            return false;
        }
    }

    private Task<IdPUser?> FindLinkedAsync(DirectoryDocument directory, string id, CancellationToken cancellationToken)
    {
        var alias = directory.Alias;
        return db.Users.FindAsync(u => u.Directory == alias && u.DirectoryId == id, cancellationToken);
    }

    private async Task<DirectoryResult> CreateAsync(DirectoryDocument directory, LdapEntry entry, string id, List<string> groups, CancellationToken cancellationToken)
    {
        var user = new IdPUser { UserName = string.Empty, Directory = directory.Alias, DirectoryId = id };
        DirectoryUserMapping.Apply(directory, entry, groups, user);
        var result = await users.CreateAsync(user);
        if (result.Succeeded)
        {
            await events.RaiseAsync(new AuditEvent("User created", user.Id, user.UserName, user.Id, "From the directory " + directory.Alias));
            return new DirectoryResult(DirectoryOutcome.Success, user);
        }

        // Another request of the same user may have created it.
        if (await FindLinkedAsync(directory, id, cancellationToken) is { } created)
        {
            return new DirectoryResult(DirectoryOutcome.Success, created);
        }

        // A local account with that name is somebody else as far as this server knows: it is never taken over.
        LogRefused(directory, entry, result);
        return new DirectoryResult(DirectoryOutcome.Refused);
    }

    private void LogRefused(DirectoryDocument directory, LdapEntry entry, IdentityResult result)
        => logger.LogWarning("The account of {Dn}, of the directory {Directory}, could not be saved: {Errors}", entry.Dn, directory.Alias, string.Join(" ", result.Errors.Select(e => e.Description)));
}
