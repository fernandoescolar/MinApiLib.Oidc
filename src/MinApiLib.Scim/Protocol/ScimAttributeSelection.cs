// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>
/// The <c>attributes</c> and <c>excludedAttributes</c> of a request (RFC 7644 section 3.9), at the top level of the
/// resource. A provider asks <see cref="Includes"/> before loading something expensive, such as the members of a
/// group; the endpoints apply <see cref="Project"/> to every resource they return.
/// </summary>
public sealed class ScimAttributeSelection
{
    private static readonly string[] Always = ["schemas", "id"];

    private readonly HashSet<string>? _included;
    private readonly HashSet<string> _excluded;

    /// <summary>Every attribute.</summary>
    public static ScimAttributeSelection All { get; } = new(null, null);

    public ScimAttributeSelection(string? attributes, string? excludedAttributes)
    {
        _included = string.IsNullOrWhiteSpace(attributes) ? null : new HashSet<string>(Names(attributes).Concat(Always), StringComparer.OrdinalIgnoreCase);
        _excluded = _included != null || string.IsNullOrWhiteSpace(excludedAttributes)
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(Names(excludedAttributes).Except(Always, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Whether the response includes the attribute.</summary>
    public bool Includes(string attribute) => _included?.Contains(attribute) ?? !_excluded.Contains(attribute);

    /// <summary>Removes from the resource the attributes the request does not want; <c>schemas</c> and <c>id</c> always stay.</summary>
    public JsonObject Project(JsonObject resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        foreach (var key in resource.Select(p => p.Key).Where(k => !Includes(k)).ToList())
        {
            resource.Remove(key);
        }

        return resource;
    }

    private static IEnumerable<string> Names(string list)
        => list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(a => ScimPath.Parse(a).Attribute);
}
