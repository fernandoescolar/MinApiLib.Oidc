// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Abstractions;

/// <summary>A search: the parsed filter, the page, the sort and the attributes the response includes.</summary>
/// <param name="Filter">The filter, or null for every resource.</param>
/// <param name="StartIndex">1-based.</param>
/// <param name="Count">How many resources to return; already capped to <see cref="ScimOptions.MaxResults"/>. Zero asks for the total only.</param>
/// <param name="SortBy">The attribute to sort by, or null for the store's default order.</param>
/// <param name="Descending">The sort order.</param>
/// <param name="Attributes">The attributes the response includes.</param>
public sealed record ScimQuery(ScimFilter? Filter, int StartIndex, int Count, string? SortBy, bool Descending, ScimAttributeSelection Attributes)
{
    /// <summary>How many resources to skip.</summary>
    public int Skip => StartIndex - 1;
}
