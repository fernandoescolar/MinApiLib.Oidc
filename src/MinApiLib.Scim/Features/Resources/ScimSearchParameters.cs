// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources;

/// <summary>The query string of a list, or the body of a <c>.search</c> (RFC 7644 section 3.4.3).</summary>
internal sealed record ScimSearchParameters(string? Filter, int? StartIndex, int? Count, string? SortBy, string? SortOrder, string? Attributes, string? ExcludedAttributes)
{
    public static ScimSearchParameters From(JsonObject body)
        => new(body.GetString("filter"), Integer(body, "startIndex"), Integer(body, "count"), body.GetString("sortBy"), body.GetString("sortOrder"), List(body, "attributes"), List(body, "excludedAttributes"));

    public ScimQuery ToQuery(ScimOptions options)
    {
        var filter = string.IsNullOrWhiteSpace(Filter) ? null : ScimFilter.Parse(Filter);
        var (start, count) = options.Paging(StartIndex, Count);
        var sortBy = string.IsNullOrWhiteSpace(SortBy) ? null : SortBy.Trim();
        var descending = string.Equals(SortOrder, "descending", StringComparison.OrdinalIgnoreCase);
        return new ScimQuery(filter, start, count, sortBy, descending, new ScimAttributeSelection(Attributes, ExcludedAttributes));
    }

    private static int? Integer(JsonObject body, string name) => body.Get(name) is JsonValue v && v.TryGetValue<int>(out var i) ? i : null;

    private static string? List(JsonObject body, string name)
        => body.Get(name) is JsonArray a ? string.Join(',', a.Select(n => n?.ToString()).Where(s => !string.IsNullOrEmpty(s))) : body.GetString(name);
}
