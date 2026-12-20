// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>The store of <c>/scim/v2/Groups</c>.</summary>
public sealed class IdPScimGroupProvider(IdPMongoContext db, IEventService events) : IScimGroupProvider
{
    public async Task<ScimPage> SearchAsync(ScimContext context, ScimQuery query, CancellationToken cancellationToken)
    {
        var translator = ScimGroupMapping.Filter(db);
        var filter = await translator.TranslateAsync(query, cancellationToken);
        var sort = translator.Sort(query, "Name");
        var total = await db.Groups.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var groups = query.Count == 0 ? [] : await db.Groups.Find(filter).Sort(sort).Skip(query.Skip).Limit(query.Count).ToListAsync(cancellationToken);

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
        var group = await db.Groups.Find(g => g.Id == id).FirstOrDefaultAsync(cancellationToken);
        return group == null ? null : await ResourceAsync(group, attributes.Includes("members"), context, cancellationToken);
    }

    public Task<JsonObject> CreateAsync(ScimContext context, JsonObject resource, CancellationToken cancellationToken)
        => SaveAsync(new IdPGroup(), resource, isNew: true, context, cancellationToken);

    public async Task<JsonObject?> ReplaceAsync(ScimContext context, string id, JsonObject resource, CancellationToken cancellationToken)
    {
        var group = await db.Groups.Find(g => g.Id == id).FirstOrDefaultAsync(cancellationToken);
        return group == null ? null : await SaveAsync(group, resource, isNew: false, context, cancellationToken);
    }

    public async Task<bool> DeleteAsync(ScimContext context, string id, CancellationToken cancellationToken)
    {
        var group = await db.Groups.Find(g => g.Id == id).FirstOrDefaultAsync(cancellationToken);
        if (group == null)
        {
            return false;
        }

        await db.Groups.DeleteOneAsync(g => g.Id == group.Id, cancellationToken);
        await db.Users.UpdateManyAsync(Builders<IdPUser>.Filter.AnyEq(u => u.Groups, group.Id), Builders<IdPUser>.Update.Pull(u => u.Groups, group.Id), cancellationToken: cancellationToken);
        await ScimAudit.RaiseAsync(events, context, "SCIM group deleted", null, group.Name);
        return true;
    }

    /// <summary>Saves the group and, when the resource lists members, makes the users' memberships match.</summary>
    private async Task<JsonObject> SaveAsync(IdPGroup group, JsonObject resource, bool isNew, ScimContext context, CancellationToken cancellationToken)
    {
        var members = await ScimGroupMapping.ApplyAsync(resource, group, db, cancellationToken);
        try
        {
            if (isNew)
            {
                await db.Groups.InsertOneAsync(group, cancellationToken: cancellationToken);
            }
            else
            {
                await db.Groups.ReplaceOneAsync(g => g.Id == group.Id, group, cancellationToken: cancellationToken);
            }
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            throw ScimException.Conflict($"A group named {group.Name} already exists.");
        }

        if (members != null)
        {
            var current = await db.Users.Find(Builders<IdPUser>.Filter.AnyEq(u => u.Groups, group.Id)).Project(u => u.Id).ToListAsync(cancellationToken);
            var added = members.Except(current, StringComparer.Ordinal).ToList();
            var removed = current.Except(members, StringComparer.Ordinal).ToList();
            if (added.Count > 0)
            {
                await db.Users.UpdateManyAsync(
                    Builders<IdPUser>.Filter.In(u => u.Id, added),
                    Builders<IdPUser>.Update.AddToSet(u => u.Groups, group.Id).Set(u => u.UpdatedAt, DateTime.UtcNow),
                    cancellationToken: cancellationToken);
            }

            if (removed.Count > 0)
            {
                await db.Users.UpdateManyAsync(
                    Builders<IdPUser>.Filter.In(u => u.Id, removed),
                    Builders<IdPUser>.Update.Pull(u => u.Groups, group.Id).Set(u => u.UpdatedAt, DateTime.UtcNow),
                    cancellationToken: cancellationToken);
            }
        }

        await ScimAudit.RaiseAsync(events, context, isNew ? "SCIM group created" : "SCIM group updated", null, group.Name);
        return await ResourceAsync(group, withMembers: true, context, cancellationToken);
    }

    private async Task<JsonObject> ResourceAsync(IdPGroup group, bool withMembers, ScimContext context, CancellationToken cancellationToken)
        => ScimGroupMapping.ToResource(group, withMembers ? await MembersAsync(group.Id, cancellationToken) : null, context);

    private async Task<List<ScimGroupMapping.Member>> MembersAsync(string groupId, CancellationToken cancellationToken)
    {
        var members = await db.Users.Find(Builders<IdPUser>.Filter.AnyEq(u => u.Groups, groupId))
            .SortBy(u => u.NormalizedUserName)
            .Project(u => new { u.Id, u.UserName, u.FirstName, u.LastName })
            .ToListAsync(cancellationToken);
        return members.Select(u => new ScimGroupMapping.Member(u.Id, new IdPUser { UserName = u.UserName, FirstName = u.FirstName, LastName = u.LastName }.DisplayName)).ToList();
    }
}
