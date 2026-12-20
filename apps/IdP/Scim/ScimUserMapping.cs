// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>
/// The SCIM User (RFC 7643 section 4.1) over <see cref="IdPUser"/>: the core attributes map to the document's fields,
/// the free attributes (<c>title</c>, <c>locale</c>, <c>department</c>, ...) to <see cref="IdPUser.Attributes"/>, so
/// they become claims under their own name.
/// </summary>
public static class ScimUserMapping
{
    /// <summary>Core attributes kept in <see cref="IdPUser.Attributes"/>, under the OpenID Connect claim name when there is one.</summary>
    private static readonly (string Scim, string Key)[] CoreAttributes =
    [
        ("nickName", "nickname"), ("profileUrl", "profile"), ("title", "title"), ("userType", "userType"),
        ("preferredLanguage", "preferredLanguage"), ("locale", "locale"), ("timezone", "zoneinfo")
    ];

    private static readonly (string Scim, string Key)[] EnterpriseAttributes =
    [
        ("employeeNumber", "employeeNumber"), ("costCenter", "costCenter"), ("organization", "organization"), ("division", "division"), ("department", "department")
    ];

    private const string ManagerKey = "manager";
    private const string PictureKey = "picture";

    public static JsonObject ToResource(IdPUser user, IEnumerable<IdPGroup> groups, ScimContext context)
    {
        var schemas = new JsonArray(ScimConstants.Schemas.User);
        var resource = new JsonObject { ["schemas"] = schemas, ["id"] = user.Id };
        if (user.ExternalId != null)
        {
            resource["externalId"] = user.ExternalId;
        }

        resource["userName"] = user.UserName;

        var name = new JsonObject();
        if (!string.IsNullOrEmpty(user.FirstName) || !string.IsNullOrEmpty(user.LastName))
        {
            name["formatted"] = user.DisplayName;
        }

        if (!string.IsNullOrEmpty(user.FirstName))
        {
            name["givenName"] = user.FirstName;
        }

        if (!string.IsNullOrEmpty(user.LastName))
        {
            name["familyName"] = user.LastName;
        }

        if (name.Count > 0)
        {
            resource["name"] = name;
        }

        resource["displayName"] = user.DisplayName;
        foreach (var (scim, key) in CoreAttributes)
        {
            if (user.Attributes.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value))
            {
                resource[scim] = value;
            }
        }

        resource["active"] = user.Enabled;
        if (!string.IsNullOrEmpty(user.Email))
        {
            resource["emails"] = new JsonArray(ScimJson.Item(user.Email, "work", primary: true));
        }

        if (!string.IsNullOrEmpty(user.PhoneNumber))
        {
            resource["phoneNumbers"] = new JsonArray(ScimJson.Item(user.PhoneNumber, "work", primary: true));
        }

        if (user.Attributes.TryGetValue(PictureKey, out var picture) && !string.IsNullOrEmpty(picture))
        {
            resource["photos"] = new JsonArray(ScimJson.Item(picture, "photo"));
        }

        resource["groups"] = new JsonArray(groups.Select(g => (JsonNode)ScimJson.Reference(g.Id, g.Name, context.GroupLocation(g.Id))).ToArray());
        resource["roles"] = new JsonArray(user.Roles.Select(r => (JsonNode)new JsonObject { ["value"] = r, ["display"] = r }).ToArray());

        var enterprise = new JsonObject();
        foreach (var (scim, key) in EnterpriseAttributes)
        {
            if (user.Attributes.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value))
            {
                enterprise[scim] = value;
            }
        }

        if (user.Attributes.TryGetValue(ManagerKey, out var manager) && !string.IsNullOrEmpty(manager))
        {
            enterprise["manager"] = new JsonObject { ["value"] = manager, ["$ref"] = context.UserLocation(manager) };
        }

        if (enterprise.Count > 0)
        {
            schemas.Add(ScimConstants.Schemas.EnterpriseUser);
            resource[ScimConstants.Schemas.EnterpriseUser] = enterprise;
        }

        resource["meta"] = ScimJson.Meta(ScimConstants.UserResourceType, user.CreatedAt, user.UpdatedAt, context.UserLocation(user.Id));
        return resource;
    }

    /// <summary>What a SCIM resource asks for that the user store applies separately.</summary>
    public readonly record struct Applied(string UserName, string? Password);

    /// <summary>
    /// Writes the attributes of the resource to the user, as a PUT does: an attribute that is absent is cleared.
    /// <c>roles</c> is the exception: absent, the roles stay (they may be managed here, not in the provisioning system).
    /// </summary>
    public static async Task<Applied> ApplyAsync(JsonObject resource, IdPUser user, IIdPDatabase db, CancellationToken cancellationToken)
    {
        var userName = resource.GetString("userName")?.Trim();
        if (string.IsNullOrEmpty(userName))
        {
            throw ScimException.InvalidValue("userName is required.");
        }

        user.ExternalId = Clean(resource.GetString("externalId"));

        var name = resource.Get("name") as JsonObject;
        user.FirstName = Clean(name?.GetString("givenName"));
        user.LastName = Clean(name?.GetString("familyName"));

        var email = Clean(resource.PrimaryValue("emails"));
        if (!string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            // The provisioning system is authoritative for the address.
            user.Email = email;
            user.EmailConfirmed = email != null;
        }

        var phone = Clean(resource.PrimaryValue("phoneNumbers"));
        if (phone != user.PhoneNumber)
        {
            user.PhoneNumber = phone;
            user.PhoneNumberConfirmed = phone != null;
        }

        if (resource.GetBoolean("active") is { } active)
        {
            user.Enabled = active;
        }

        foreach (var (scim, key) in CoreAttributes)
        {
            SetAttribute(user, key, resource.GetString(scim));
        }

        SetAttribute(user, PictureKey, resource.PrimaryValue("photos"));

        var enterprise = resource.Get(ScimConstants.Schemas.EnterpriseUser) as JsonObject;
        foreach (var (scim, key) in EnterpriseAttributes)
        {
            SetAttribute(user, key, enterprise?.GetString(scim));
        }

        SetAttribute(user, ManagerKey, (enterprise?.Get("manager") as JsonObject)?.GetString("value") ?? (enterprise?.Get("manager") as JsonValue)?.ToString());

        if (resource.Get("roles") is JsonArray)
        {
            var wanted = resource.Values("roles").Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var known = await db.Roles.ListAsync(r => r.Select(role => role.Name), cancellationToken);
            var unknown = wanted.Except(known, StringComparer.OrdinalIgnoreCase).ToList();
            if (unknown.Count > 0)
            {
                throw ScimException.InvalidValue($"Unknown roles: {string.Join(", ", unknown)}.");
            }

            user.Roles = wanted.Select(w => known.First(k => k.Equals(w, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        return new Applied(userName, Clean(resource.GetString("password")));
    }

    private static void SetAttribute(IdPUser user, string key, string? value)
    {
        value = Clean(value);
        if (value == null)
        {
            user.Attributes.Remove(key);
        }
        else
        {
            user.Attributes[key] = value;
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
