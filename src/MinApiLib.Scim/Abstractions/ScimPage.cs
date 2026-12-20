// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Abstractions;

/// <summary>A page of a search: the resources, before projection, and the total that matched.</summary>
public sealed record ScimPage(IReadOnlyList<JsonObject> Resources, long Total)
{
    /// <summary>No resources.</summary>
    public static ScimPage Empty { get; } = new([], 0);
}
