// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>
/// Applies a PATCH (RFC 7644 section 3.5.2) to the JSON of a resource. The endpoints then read the patched JSON as
/// they would read the body of a PUT, so every attribute is handled once. Tolerant of what provisioning systems send:
/// capitalized operations, <c>"True"</c> strings for booleans, dotted and URN-prefixed keys in a value without path,
/// and <c>emails[type eq "work"].value</c> on an attribute that has no items yet.
/// </summary>
internal static class ScimPatch
{
    /// <param name="resource">The resource as it is; changed in place.</param>
    /// <param name="patch">The PatchOp body.</param>
    /// <param name="coreSchema">The resource's schema URN; attributes of other schemas go under their URN.</param>
    /// <exception cref="ScimException">The PatchOp is malformed or targets what it cannot.</exception>
    public static void Apply(JsonObject resource, JsonObject patch, string coreSchema)
    {
        ArgumentNullException.ThrowIfNull(resource);
        ArgumentNullException.ThrowIfNull(patch);

        if (patch.Get("Operations") is not JsonArray operations || operations.Count == 0)
        {
            throw new ScimException(StatusCodes.Status400BadRequest, "The PatchOp needs at least one operation in Operations.", ScimTypes.InvalidSyntax);
        }

        foreach (var node in operations)
        {
            if (node is not JsonObject operation)
            {
                throw new ScimException(StatusCodes.Status400BadRequest, "Every operation must be an object.", ScimTypes.InvalidSyntax);
            }

            var op = operation.GetString("op")?.ToLowerInvariant() ?? throw new ScimException(StatusCodes.Status400BadRequest, "An operation needs op.", ScimTypes.InvalidSyntax);
            if (op is not ("add" or "replace" or "remove"))
            {
                throw new ScimException(StatusCodes.Status400BadRequest, $"Unknown operation '{op}'.", ScimTypes.InvalidSyntax);
            }

            var path = operation.GetString("path");
            var value = operation.Get("value");
            if (string.IsNullOrWhiteSpace(path))
            {
                if (op == "remove")
                {
                    throw new ScimException(StatusCodes.Status400BadRequest, "A remove operation needs a path.", ScimTypes.NoTarget);
                }

                if (value is not JsonObject values)
                {
                    throw new ScimException(StatusCodes.Status400BadRequest, "Without a path, the value must be an object of attributes.", ScimTypes.InvalidValue);
                }

                foreach (var (key, item) in values.ToList())
                {
                    if (item is JsonObject extension && IsSchema(key, resource, coreSchema))
                    {
                        // "urn:...:enterprise:2.0:User": { "department": "..." }: the attributes of that schema.
                        foreach (var (name, nested) in extension.ToList())
                        {
                            ApplyTo(resource, op, ScimPath.Parse(key + ":" + name), nested, coreSchema);
                        }

                        continue;
                    }

                    ApplyTo(resource, op, ScimPath.Parse(key), item, coreSchema);
                }
            }
            else
            {
                ApplyTo(resource, op, ScimPath.Parse(path), value, coreSchema);
            }
        }
    }

    /// <summary>Whether a key of a value without path is a schema URN rather than an attribute: the resource's own, one it lists, or a standard one.</summary>
    private static bool IsSchema(string key, JsonObject resource, string coreSchema)
    {
        if (!key.StartsWith("urn:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (key.Equals(coreSchema, StringComparison.OrdinalIgnoreCase)
            || key.Equals(ScimConstants.Schemas.User, StringComparison.OrdinalIgnoreCase)
            || key.Equals(ScimConstants.Schemas.EnterpriseUser, StringComparison.OrdinalIgnoreCase)
            || key.Equals(ScimConstants.Schemas.Group, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return resource.Get("schemas") is JsonArray schemas && schemas.Any(s => s?.ToString().Equals(key, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static void ApplyTo(JsonObject resource, string op, ScimPath path, JsonNode? value, string coreSchema)
    {
        // Extension attributes live under their schema URN; core attributes at the top level.
        var container = resource;
        if (path.Schema != null && !path.Schema.Equals(coreSchema, StringComparison.OrdinalIgnoreCase))
        {
            if (resource.Get(path.Schema) is not JsonObject extension)
            {
                if (op == "remove")
                {
                    return;
                }

                extension = new JsonObject();
                resource.Set(path.Schema, extension);
                if (resource.Get("schemas") is JsonArray schemas && !schemas.Any(s => s?.ToString().Equals(path.Schema, StringComparison.OrdinalIgnoreCase) == true))
                {
                    schemas.Add(path.Schema);
                }
            }

            container = extension;
        }

        if (path.ValueFilter == null && path.SubAttribute == null && path.Attribute.Contains(':', StringComparison.Ordinal))
        {
            throw new ScimException(StatusCodes.Status400BadRequest, $"'{path}' is not an attribute path.", ScimTypes.InvalidPath);
        }

        if (path.ValueFilter != null)
        {
            ApplyWithFilter(container, op, path, value);
        }
        else if (path.SubAttribute != null)
        {
            ApplySubAttribute(container, op, path, value);
        }
        else
        {
            ApplyAttribute(container, op, path.Attribute, value);
        }
    }

    private static void ApplyAttribute(JsonObject container, string op, string attribute, JsonNode? value)
    {
        switch (op)
        {
            case "remove":
                container.Unset(attribute);
                return;
            case "replace":
                container.Set(attribute, Clone(value));
                return;
        }

        // add
        var existing = container.Get(attribute);
        switch (existing)
        {
            case JsonArray array:
                foreach (var item in value is JsonArray items ? items.ToList() : [value])
                {
                    if (!Contains(array, item))
                    {
                        array.Add(Clone(item));
                    }
                }

                return;
            case JsonObject complex when value is JsonObject values:
                foreach (var (key, item) in values.ToList())
                {
                    ApplyAttribute(complex, "add", key, item);
                }

                return;
            default:
                container.Set(attribute, Clone(value));
                return;
        }
    }

    private static void ApplySubAttribute(JsonObject container, string op, ScimPath path, JsonNode? value)
    {
        var sub = path.SubAttribute!;
        switch (container.Get(path.Attribute))
        {
            case JsonObject complex:
                ApplyAttribute(complex, op, sub, value);
                return;
            case JsonArray items:
                // A multi-valued complex attribute without a filter: every item.
                foreach (var item in items.OfType<JsonObject>())
                {
                    ApplyAttribute(item, op, sub, value);
                }

                return;
            default:
                if (op == "remove")
                {
                    return;
                }

                var created = new JsonObject();
                container.Set(path.Attribute, created);
                ApplyAttribute(created, op, sub, value);
                return;
        }
    }

    private static void ApplyWithFilter(JsonObject container, string op, ScimPath path, JsonNode? value)
    {
        var filter = path.ValueFilter!;
        if (container.Get(path.Attribute) is not JsonArray items)
        {
            if (op == "remove")
            {
                return;
            }

            items = [];
            container.Set(path.Attribute, items);
        }

        var matched = items.Where(i => ScimFilterEvaluator.Matches(filter, i)).ToList();
        switch (op)
        {
            case "remove":
                if (path.SubAttribute == null)
                {
                    foreach (var item in matched)
                    {
                        items.Remove(item);
                    }
                }
                else
                {
                    foreach (var item in matched.OfType<JsonObject>())
                    {
                        item.Unset(path.SubAttribute);
                    }
                }

                return;

            default:
                if (matched.Count == 0)
                {
                    // Nothing matches yet: create the item the filter describes (emails[type eq "work"].value on a user without e-mail).
                    var created = ItemFrom(filter) ?? throw new ScimException(StatusCodes.Status400BadRequest, $"No value matches {path}.", ScimTypes.NoTarget);
                    items.Add(created);
                    matched.Add(created);
                }

                foreach (var item in matched)
                {
                    if (path.SubAttribute != null)
                    {
                        if (item is JsonObject complex)
                        {
                            ApplyAttribute(complex, op, path.SubAttribute, value);
                        }
                    }
                    else
                    {
                        var index = items.IndexOf(item);
                        items[index] = Clone(value);
                    }
                }

                return;
        }
    }

    /// <summary>An item that satisfies a conjunction of equalities: <c>type eq "work" and primary eq true</c>.</summary>
    private static JsonObject? ItemFrom(ScimFilter filter)
    {
        var item = new JsonObject();
        return Fill(filter, item) ? item : null;

        static bool Fill(ScimFilter filter, JsonObject item)
        {
            switch (filter)
            {
                case ScimLogical { And: true } logical:
                    return Fill(logical.Left, item) && Fill(logical.Right, item);
                case ScimComparison { Operator: var op } comparison when op.Equals(ScimOperators.Equal, StringComparison.OrdinalIgnoreCase) && comparison.Path.SubAttribute == null:
                    item[comparison.Path.Attribute] = Clone(comparison.Value);
                    return true;
                default:
                    return false;
            }
        }
    }

    /// <summary>Whether a multi-valued attribute already has the item: same plain value, or same <c>value</c> sub-attribute.</summary>
    private static bool Contains(JsonArray array, JsonNode? item)
    {
        var key = item switch
        {
            JsonObject o => o.GetString("value"),
            JsonValue v => v.ToString(),
            _ => null
        };
        if (key == null)
        {
            return false;
        }

        return array.Any(existing => (existing switch
        {
            JsonObject o => o.GetString("value"),
            JsonValue v => v.ToString(),
            _ => null
        }) is { } k && k.Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    private static JsonNode? Clone(JsonNode? node) => node?.DeepClone();
}
