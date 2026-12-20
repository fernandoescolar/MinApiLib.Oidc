// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>The store of <c>/scim/v2/Groups</c>.</summary>
public sealed class IdPScimGroupProvider(IIdPDatabase db, IScimDirectory directory, ScimAdministrators administrators, IEventService events) : IScimGroupProvider
{
    public async Task<ScimPage> SearchAsync(ScimContext context, ScimQuery query, CancellationToken cancellationToken)
    {
        var (groups, total) = await directory.SearchGroupsAsync(query, cancellationToken);

        // Entra ID lists groups with excludedAttributes=members: their members are not loaded then.
        var withMembers = query.Attributes.Includes("members");
        var resources = new List<JsonObject>();
        foreach (var group in groups)
        {
            resources.Add(await ResourceAsync(group, withMembers, context, cancellationToken));
        }

        return new ScimPage(resources, total);
    }

    public async Task<JsonObject?> GetAsync(ScimContext context, string id, ScimAttributeSelection attributes, CancellationToken cancellationToken)
    {
        var group = await db.Groups.FindAsync(g => g.Id == id, cancellationToken);
        return group == null ? null : await ResourceAsync(group, attributes.Includes("members"), context, cancellationToken);
    }

    public Task<JsonObject> CreateAsync(ScimContext context, JsonObject resource, CancellationToken cancellationToken)
        => SaveAsync(new IdPGroup(), resource, isNew: true, context, cancellationToken);

    public async Task<JsonObject?> ReplaceAsync(ScimContext context, string id, JsonObject resource, CancellationToken cancellationToken)
    {
        var group = await db.Groups.FindAsync(g => g.Id == id, cancellationToken);
        return group == null ? null : await SaveAsync(group, resource, isNew: false, context, cancellationToken);
    }

    public async Task<bool> DeleteAsync(ScimContext context, string id, CancellationToken cancellationToken)
    {
        var group = await db.Groups.FindAsync(g => g.Id == id, cancellationToken);
        if (group == null)
        {
            return false;
        }

        administrators.Check(context, group.Roles);
        await db.Groups.DeleteAsync(g => g.Id == group.Id, cancellationToken);
        await db.Users.RemoveFromGroupAsync(group.Id, null, cancellationToken);
        await ScimAudit.RaiseAsync(events, context, "SCIM group deleted", null, group.Name);
        return true;
    }

    /// <summary>Saves the group and, when the resource lists members, makes the users' memberships match.</summary>
    private async Task<JsonObject> SaveAsync(IdPGroup group, JsonObject resource, bool isNew, ScimContext context, CancellationToken cancellationToken)
    {
        // Its members get its roles.
        administrators.Check(context, group.Roles);
        var members = await ScimGroupMapping.ApplyAsync(resource, group, db, cancellationToken);
        try
        {
            if (isNew)
            {
                await db.Groups.InsertAsync(group, cancellationToken);
            }
            else
            {
                await db.Groups.ReplaceAsync(group, cancellationToken);
            }
        }
        catch (DuplicateKeyException)
        {
            throw ScimException.Conflict($"A group named {group.Name} already exists.");
        }

        if (members != null)
        {
            var current = await db.Users.ListAsync(users => users.Where(u => u.Groups.Contains(group.Id)).Select(u => u.Id), cancellationToken);
            var added = members.Except(current, StringComparer.Ordinal).ToList();
            var removed = current.Except(members, StringComparer.Ordinal).ToList();
            if (added.Count > 0)
            {
                await db.Users.AddToGroupAsync(group.Id, added, cancellationToken);
            }

            if (removed.Count > 0)
            {
                await db.Users.RemoveFromGroupAsync(group.Id, removed, cancellationToken);
            }
        }

        await ScimAudit.RaiseAsync(events, context, isNew ? "SCIM group created" : "SCIM group updated", null, group.Name);
        return await ResourceAsync(group, withMembers: true, context, cancellationToken);
    }

    private async Task<JsonObject> ResourceAsync(IdPGroup group, bool withMembers, ScimContext context, CancellationToken cancellationToken)
        => ScimGroupMapping.ToResource(group, withMembers ? await MembersAsync(group.Id, cancellationToken) : null, context);

    private async Task<List<ScimGroupMapping.Member>> MembersAsync(string groupId, CancellationToken cancellationToken)
    {
        var members = await db.Users.ListAsync(
            users => users.Where(u => u.Groups.Contains(groupId)).OrderBy(u => u.NormalizedUserName).Select(u => new { u.Id, u.UserName, u.FirstName, u.LastName }), cancellationToken);
        return members.Select(u => new ScimGroupMapping.Member(u.Id, new IdPUser { UserName = u.UserName, FirstName = u.FirstName, LastName = u.LastName }.DisplayName)).ToList();
    }
}
