// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.MongoDB;

/// <param name="Field">The field of the document.</param>
/// <param name="Kind">How it compares.</param>
/// <param name="NormalizedField">For strings: the upper-case copy that an equality can use (indexed).</param>
/// <param name="Resolve">For attributes that are not in the document: builds the filter from the comparison (members of a group).</param>
public sealed record ScimAttributeMap<T>(string Field, ScimAttributeKind Kind, string? NormalizedField = null, Func<ScimComparison, CancellationToken, Task<FilterDefinition<T>>>? Resolve = null);
