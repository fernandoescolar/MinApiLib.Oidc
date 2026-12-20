// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>
/// Case-insensitive access to the attributes of a SCIM JSON object (attribute names are case-insensitive, RFC 7643
/// section 2.1), and the shapes every resource shares: <c>meta</c>, multi-valued items, list responses.
/// </summary>
public static class ScimJson
{
    /// <summary>The key of the attribute as the object spells it, or null.</summary>
    public static string? KeyOf(this JsonObject obj, string name)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return obj.FirstOrDefault(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Key;
    }

    public static JsonNode? Get(this JsonObject obj, string name) => obj.KeyOf(name) is { } key ? obj[key] : null;

    public static string? GetString(this JsonObject obj, string name) => obj.Get(name) is JsonValue value && value.TryGetValue<string>(out var s) ? s : null;

    /// <summary>A boolean, also from the strings <c>"True"</c> and <c>"False"</c> that some provisioning systems send.</summary>
    /// <exception cref="ScimException">The attribute is there and is not a boolean.</exception>
    public static bool? GetBoolean(this JsonObject obj, string name)
    {
        if (obj.Get(name) is not JsonValue node)
        {
            return null;
        }

        if (node.TryGetValue<bool>(out var b))
        {
            return b;
        }

        if (node.TryGetValue<string>(out var s) && bool.TryParse(s, out b))
        {
            return b;
        }

        throw new ScimException(StatusCodes.Status400BadRequest, $"{name} must be a boolean.", ScimTypes.InvalidValue);
    }

    /// <summary>Sets the attribute, replacing one spelled with another case.</summary>
    public static void Set(this JsonObject obj, string name, JsonNode? value)
    {
        var existing = obj.KeyOf(name);
        if (existing != null && existing != name)
        {
            obj.Remove(existing);
        }

        obj[name] = value;
    }

    public static void Unset(this JsonObject obj, string name)
    {
        if (obj.KeyOf(name) is { } key)
        {
            obj.Remove(key);
        }
    }

    /// <summary>The <c>value</c> of the primary item of a multi-valued attribute, or of its first item, or the item itself when it is a plain string.</summary>
    public static string? PrimaryValue(this JsonObject obj, string name)
    {
        if (obj.Get(name) is not JsonArray items || items.Count == 0)
        {
            return null;
        }

        var pick = items.FirstOrDefault(i => i is JsonObject o && o.GetBoolean("primary") == true) ?? items.FirstOrDefault(i => i != null);
        return pick switch
        {
            JsonObject o => o.GetString("value"),
            JsonValue v when v.TryGetValue<string>(out var s) => s,
            _ => null
        };
    }

    /// <summary>The <c>value</c> of every item of a multi-valued attribute (objects with <c>value</c>, or plain strings).</summary>
    public static IEnumerable<string> Values(this JsonObject obj, string name)
    {
        if (obj.Get(name) is not JsonArray items)
        {
            return [];
        }

        return items.Select(i => i switch
        {
            JsonObject o => o.GetString("value"),
            JsonValue v => v.ToString(),
            _ => null
        }).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim());
    }

    /// <summary>An item of a multi-valued attribute: <c>{ "value": ..., "type": ..., "primary": true }</c>.</summary>
    public static JsonObject Item(string value, string? type = null, bool primary = false)
    {
        var item = new JsonObject { ["value"] = value };
        if (type != null)
        {
            item["type"] = type;
        }

        if (primary)
        {
            item["primary"] = true;
        }

        return item;
    }

    /// <summary>A reference to another resource: <c>{ "value": id, "display": ..., "$ref": location }</c>.</summary>
    public static JsonObject Reference(string value, string? display, string location)
    {
        var item = new JsonObject { ["value"] = value };
        if (display != null)
        {
            item["display"] = display;
        }

        item["$ref"] = location;
        return item;
    }

    /// <summary>A timestamp as SCIM writes it: UTC, ISO 8601 with milliseconds.</summary>
    public static string Timestamp(DateTime value) => value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    /// <summary>The <c>meta</c> attribute of a resource (RFC 7643 section 3.1).</summary>
    public static JsonObject Meta(string resourceType, DateTime created, DateTime lastModified, string location)
        => new()
        {
            ["resourceType"] = resourceType,
            ["created"] = Timestamp(created),
            ["lastModified"] = Timestamp(lastModified),
            ["location"] = location
        };

    /// <summary>A list response (RFC 7644 section 3.4.2).</summary>
    public static JsonObject ListResponse(IEnumerable<JsonNode> resources, long total, int startIndex, int itemsPerPage)
        => new()
        {
            ["schemas"] = new JsonArray(ScimConstants.Schemas.ListResponse),
            ["totalResults"] = total,
            ["startIndex"] = startIndex,
            ["itemsPerPage"] = itemsPerPage,
            ["Resources"] = new JsonArray(resources.ToArray())
        };
}
