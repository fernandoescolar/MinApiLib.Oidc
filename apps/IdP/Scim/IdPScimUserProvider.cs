// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>The store of <c>/scim/v2/Users</c>: the users of ASP.NET Core Identity.</summary>
public sealed class IdPScimUserProvider(UserManager<IdPUser> users, IIdPDatabase db, IScimDirectory directory, IPersistedGrantStore grants, UserTokens tokens, ScimAdministrators administrators, IEventService events) : IScimUserProvider
{
    public async Task<ScimPage> SearchAsync(ScimContext context, ScimQuery query, CancellationToken cancellationToken)
    {
        var (page, total) = await directory.SearchUsersAsync(query, cancellationToken);

        var groupIds = page.SelectMany(u => u.Groups).Distinct().ToList();
        var groups = groupIds.Count == 0 ? [] : await db.Groups.ListAsync(all => all.Where(g => groupIds.Contains(g.Id)), cancellationToken);
        var resources = page.Select(u => ScimUserMapping.ToResource(u, groups.Where(g => u.Groups.Contains(g.Id)).OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase), context)).ToList();
        return new ScimPage(resources, total);
    }

    public async Task<JsonObject?> GetAsync(ScimContext context, string id, ScimAttributeSelection attributes, CancellationToken cancellationToken)
    {
        var user = await db.Users.FindAsync(u => u.Id == id, cancellationToken);
        return user == null ? null : await ResourceAsync(user, context, cancellationToken);
    }

    public async Task<JsonObject> CreateAsync(ScimContext context, JsonObject resource, CancellationToken cancellationToken)
    {
        var user = new IdPUser();
        var applied = await ScimUserMapping.ApplyAsync(resource, user, db, cancellationToken);
        user.UserName = applied.UserName;
        administrators.Check(context, user.Roles);

        var result = applied.Password == null ? await users.CreateAsync(user) : await users.CreateAsync(user, applied.Password);
        Check(result);

        await ScimAudit.RaiseAsync(events, context, "SCIM user created", user.Id, user.UserName);
        return await ResourceAsync(user, context, cancellationToken);
    }

    public async Task<JsonObject?> ReplaceAsync(ScimContext context, string id, JsonObject resource, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(id);
        if (user == null)
        {
            return null;
        }

        await administrators.CheckAsync(context, user, cancellationToken);
        var wasEnabled = user.Enabled;
        var applied = await ScimUserMapping.ApplyAsync(resource, user, db, cancellationToken);
        administrators.Check(context, user.Roles);
        if (applied.Password != null && user.Directory != null)
        {
            throw ScimException.InvalidValue("The password of this user is in its directory.");
        }

        if (wasEnabled != user.Enabled)
        {
            user.DisabledByDirectory = false;
        }

        if (applied.UserName != user.UserName)
        {
            Check(await users.SetUserNameAsync(user, applied.UserName));
        }

        Check(await users.UpdateAsync(user));

        if (applied.Password != null)
        {
            if (user.PasswordHash != null)
            {
                await users.RemovePasswordAsync(user);
            }

            Check(await users.AddPasswordAsync(user, applied.Password));
        }

        if ((wasEnabled && !user.Enabled) || applied.Password != null)
        {
            // The sessions and the tokens of the applications end at once.
            await users.UpdateSecurityStampAsync(user);
            await tokens.RevokeAsync(user);
        }

        await ScimAudit.RaiseAsync(events, context, "SCIM user updated", user.Id, user.UserName);
        return await ResourceAsync(user, context, cancellationToken);
    }

    public async Task<bool> DeleteAsync(ScimContext context, string id, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(id);
        if (user == null)
        {
            return false;
        }

        await administrators.CheckAsync(context, user, cancellationToken);
        await grants.RemoveAllAsync(new PersistedGrantFilter { SubjectId = user.Id });
        await users.DeleteAsync(user);
        await ScimAudit.RaiseAsync(events, context, "SCIM user deleted", user.Id, user.UserName);
        return true;
    }

    private async Task<JsonObject> ResourceAsync(IdPUser user, ScimContext context, CancellationToken cancellationToken)
    {
        var groups = await db.GroupsOfAsync(user, cancellationToken);
        return ScimUserMapping.ToResource(user, groups, context);
    }

    /// <summary>Duplicates are conflicts (<c>uniqueness</c>); anything else the store rejects is an invalid value.</summary>
    private static void Check(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var detail = string.Join(" ", result.Errors.Select(e => e.Description));
        throw result.Errors.Any(e => e.Code.StartsWith("Duplicate", StringComparison.Ordinal)) ? ScimException.Conflict(detail) : ScimException.InvalidValue(detail);
    }
}
