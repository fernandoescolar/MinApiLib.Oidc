// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>
/// The discovery documents: the resource types (RFC 7643 section 6) and the schemas of the core User, the enterprise
/// User extension and the core Group (section 7). A host with other attributes adds its own with
/// <see cref="Attribute"/> and <see cref="Schema"/>, through <see cref="ScimOptions.Schemas"/>.
/// </summary>
public static class ScimSchemas
{
    /// <summary>The <c>User</c> resource type, at <c>/Users</c>, with the enterprise extension.</summary>
    public static JsonObject UserResourceType(string baseUrl)
        => ResourceType(baseUrl, ScimConstants.UserResourceType, ScimConstants.UsersEndpoint, "User Account", ScimConstants.Schemas.User, ScimConstants.Schemas.EnterpriseUser);

    /// <summary>The <c>Group</c> resource type, at <c>/Groups</c>.</summary>
    public static JsonObject GroupResourceType(string baseUrl)
        => ResourceType(baseUrl, ScimConstants.GroupResourceType, ScimConstants.GroupsEndpoint, "Group", ScimConstants.Schemas.Group);

    /// <summary>A resource type (RFC 7643 section 6).</summary>
    public static JsonObject ResourceType(string baseUrl, string name, string endpoint, string description, string schema, params string[] extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        var type = new JsonObject
        {
            ["schemas"] = new JsonArray(ScimConstants.Schemas.ResourceType),
            ["id"] = name,
            ["name"] = name,
            ["endpoint"] = endpoint,
            ["description"] = description,
            ["schema"] = schema
        };
        if (extensions.Length > 0)
        {
            type["schemaExtensions"] = new JsonArray(extensions.Select(e => (JsonNode)new JsonObject { ["schema"] = e, ["required"] = false }).ToArray());
        }

        type["meta"] = new JsonObject { ["resourceType"] = "ResourceType", ["location"] = baseUrl + "/ResourceTypes/" + name };
        return type;
    }

    /// <summary>The core User schema (RFC 7643 section 4.1), without <c>addresses</c>, <c>ims</c>, <c>entitlements</c> and <c>x509Certificates</c>.</summary>
    public static JsonObject User(string baseUrl)
        => Schema(ScimConstants.Schemas.User, "User", "User Account", baseUrl,
            Attribute("userName", "string", required: true, uniqueness: "server"),
            Attribute("name", "complex", subAttributes:
            [
                Attribute("formatted", "string", mutability: "readOnly"),
                Attribute("givenName", "string"),
                Attribute("familyName", "string")
            ]),
            Attribute("displayName", "string", mutability: "readOnly"),
            Attribute("nickName", "string"),
            Attribute("profileUrl", "reference", referenceTypes: ["external"]),
            Attribute("title", "string"),
            Attribute("userType", "string"),
            Attribute("preferredLanguage", "string"),
            Attribute("locale", "string"),
            Attribute("timezone", "string"),
            Attribute("active", "boolean"),
            Attribute("password", "string", mutability: "writeOnly", returned: "never"),
            Attribute("emails", "complex", multiValued: true, subAttributes:
            [
                Attribute("value", "string"),
                Attribute("type", "string", canonicalValues: ["work", "home", "other"]),
                Attribute("primary", "boolean")
            ]),
            Attribute("phoneNumbers", "complex", multiValued: true, subAttributes:
            [
                Attribute("value", "string"),
                Attribute("type", "string", canonicalValues: ["work", "home", "mobile", "other"]),
                Attribute("primary", "boolean")
            ]),
            Attribute("photos", "complex", multiValued: true, subAttributes:
            [
                Attribute("value", "reference", referenceTypes: ["external"]),
                Attribute("type", "string", canonicalValues: ["photo", "thumbnail"])
            ]),
            Attribute("groups", "complex", multiValued: true, mutability: "readOnly", subAttributes:
            [
                Attribute("value", "string", mutability: "readOnly"),
                Attribute("$ref", "reference", mutability: "readOnly", referenceTypes: ["Group"]),
                Attribute("display", "string", mutability: "readOnly")
            ]),
            Attribute("roles", "complex", multiValued: true, subAttributes:
            [
                Attribute("value", "string"),
                Attribute("display", "string", mutability: "readOnly")
            ]));

    /// <summary>The enterprise User extension (RFC 7643 section 4.3).</summary>
    public static JsonObject EnterpriseUser(string baseUrl)
        => Schema(ScimConstants.Schemas.EnterpriseUser, "EnterpriseUser", "Enterprise User", baseUrl,
            Attribute("employeeNumber", "string"),
            Attribute("costCenter", "string"),
            Attribute("organization", "string"),
            Attribute("division", "string"),
            Attribute("department", "string"),
            Attribute("manager", "complex", subAttributes:
            [
                Attribute("value", "string"),
                Attribute("$ref", "reference", referenceTypes: ["User"]),
                Attribute("displayName", "string", mutability: "readOnly")
            ]));

    /// <summary>The core Group schema (RFC 7643 section 4.2).</summary>
    public static JsonObject Group(string baseUrl)
        => Schema(ScimConstants.Schemas.Group, "Group", "Group", baseUrl,
            Attribute("displayName", "string", required: true, uniqueness: "server"),
            Attribute("members", "complex", multiValued: true, subAttributes:
            [
                Attribute("value", "string", mutability: "immutable"),
                Attribute("$ref", "reference", mutability: "immutable", referenceTypes: ["User"]),
                Attribute("display", "string", mutability: "readOnly")
            ]));

    /// <summary>A schema (RFC 7643 section 7).</summary>
    public static JsonObject Schema(string id, string name, string description, string baseUrl, params JsonObject[] attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        return new JsonObject
        {
            ["schemas"] = new JsonArray(ScimConstants.Schemas.Schema),
            ["id"] = id,
            ["name"] = name,
            ["description"] = description,
            ["attributes"] = new JsonArray(attributes.Cast<JsonNode>().ToArray()),
            ["meta"] = new JsonObject { ["resourceType"] = "Schema", ["location"] = baseUrl + "/Schemas/" + id }
        };
    }

    /// <summary>An attribute definition (RFC 7643 section 7).</summary>
    public static JsonObject Attribute(string name, string type, bool multiValued = false, bool required = false, bool caseExact = false, string mutability = "readWrite",
        string returned = "default", string uniqueness = "none", JsonObject[]? subAttributes = null, string[]? canonicalValues = null, string[]? referenceTypes = null)
    {
        var attribute = new JsonObject
        {
            ["name"] = name,
            ["type"] = type,
            ["multiValued"] = multiValued,
            ["description"] = name,
            ["required"] = required,
            ["caseExact"] = caseExact,
            ["mutability"] = mutability,
            ["returned"] = returned,
            ["uniqueness"] = uniqueness
        };
        if (subAttributes != null)
        {
            attribute["subAttributes"] = new JsonArray(subAttributes.Cast<JsonNode>().ToArray());
        }

        if (canonicalValues != null)
        {
            attribute["canonicalValues"] = new JsonArray(canonicalValues.Select(v => (JsonNode)v).ToArray());
        }

        if (referenceTypes != null)
        {
            attribute["referenceTypes"] = new JsonArray(referenceTypes.Select(v => (JsonNode)v).ToArray());
        }

        return attribute;
    }
}
