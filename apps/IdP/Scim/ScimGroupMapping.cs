// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>
/// The SCIM Group (RFC 7643 section 4.2) over <see cref="IdPGroup"/>. Membership is stored on the users
/// (<see cref="IdPUser.Groups"/>), so the members of a group are a query, and a change of members updates the users.
/// </summary>
public static class ScimGroupMapping
{
    public static ScimMongoFilter<IdPGroup> Filter(IdPMongoContext db) => new(new Dictionary<string, ScimAttributeMap<IdPGroup>>(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = new("_id", ScimAttributeKind.Identifier),
        ["externalId"] = new("ExternalId", ScimAttributeKind.Identifier),
        ["displayName"] = new("Name", ScimAttributeKind.Text),
        ["meta.created"] = new("CreatedAt", ScimAttributeKind.DateTime),
        ["meta.lastModified"] = new("UpdatedAt", ScimAttributeKind.DateTime),
        ["members"] = new("Members", ScimAttributeKind.Identifier, Resolve: (comparison, ct) => MembersAsync(db, comparison, ct)),
        ["members.value"] = new("Members", ScimAttributeKind.Identifier, Resolve: (comparison, ct) => MembersAsync(db, comparison, ct)),
        ["members.type"] = new("Members", ScimAttributeKind.Implicit),
        ["members.display"] = new("Members", ScimAttributeKind.Implicit)
    });

    /// <summary><c>members eq "userId"</c>: the groups of that user.</summary>
    private static async Task<FilterDefinition<IdPGroup>> MembersAsync(IdPMongoContext db, ScimComparison comparison, CancellationToken cancellationToken)
    {
        if (!comparison.Operator.Equals(ScimOperators.Equal, StringComparison.OrdinalIgnoreCase) || comparison.Value is not JsonValue value || !value.TryGetValue<string>(out var userId))
        {
            throw new ScimException(StatusCodes.Status400BadRequest, "members can only be compared with eq and a user id.", ScimTypes.InvalidFilter);
        }

        var groups = await db.Users.Find(u => u.Id == userId).Project(u => u.Groups).FirstOrDefaultAsync(cancellationToken) ?? [];
        return Builders<IdPGroup>.Filter.In(g => g.Id, groups);
    }

    public sealed record Member(string Id, string Display);

    public static JsonObject ToResource(IdPGroup group, IEnumerable<Member>? members, ScimContext context)
    {
        var resource = new JsonObject { ["schemas"] = new JsonArray(ScimConstants.Schemas.Group), ["id"] = group.Id };
        if (group.ExternalId != null)
        {
            resource["externalId"] = group.ExternalId;
        }

        resource["displayName"] = group.Name;
        if (members != null)
        {
            resource["members"] = new JsonArray(members.Select(m => (JsonNode)ScimJson.Reference(m.Id, m.Display, context.UserLocation(m.Id))).ToArray());
        }

        resource["meta"] = ScimJson.Meta(ScimConstants.GroupResourceType, group.CreatedAt, group.UpdatedAt ?? group.CreatedAt, context.GroupLocation(group.Id));
        return resource;
    }

    /// <summary>Writes the resource to the group; the member ids come back (null when the resource has no <c>members</c>, which leaves them as they are).</summary>
    public static async Task<List<string>?> ApplyAsync(JsonObject resource, IdPGroup group, IdPMongoContext db, CancellationToken cancellationToken)
    {
        var name = resource.GetString("displayName")?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            throw ScimException.InvalidValue("displayName is required.");
        }

        group.Name = name;
        group.ExternalId = string.IsNullOrWhiteSpace(resource.GetString("externalId")) ? null : resource.GetString("externalId")!.Trim();
        group.UpdatedAt = DateTime.UtcNow;

        if (resource.Get("members") is not JsonArray)
        {
            return null;
        }

        var ids = resource.Values("members").Distinct(StringComparer.Ordinal).ToList();
        if (ids.Count > 0)
        {
            var known = await db.Users.Find(Builders<IdPUser>.Filter.In(u => u.Id, ids)).Project(u => u.Id).ToListAsync(cancellationToken);
            var unknown = ids.Except(known, StringComparer.Ordinal).ToList();
            if (unknown.Count > 0)
            {
                throw ScimException.InvalidValue($"Unknown members: {string.Join(", ", unknown)}.");
            }
        }

        return ids;
    }
}
