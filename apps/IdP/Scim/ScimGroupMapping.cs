// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>
/// The SCIM Group (RFC 7643 section 4.2) over <see cref="IdPGroup"/>. Membership is stored on the users
/// (<see cref="IdPUser.Groups"/>), so the members of a group are a query, and a change of members updates the users.
/// </summary>
public static class ScimGroupMapping
{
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
    public static async Task<List<string>?> ApplyAsync(JsonObject resource, IdPGroup group, IIdPDatabase db, CancellationToken cancellationToken)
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
            var known = await db.Users.ListAsync(users => users.Where(u => ids.Contains(u.Id)).Select(u => u.Id), cancellationToken);
            var unknown = ids.Except(known, StringComparer.Ordinal).ToList();
            if (unknown.Count > 0)
            {
                throw ScimException.InvalidValue($"Unknown members: {string.Join(", ", unknown)}.");
            }
        }

        return ids;
    }
}
