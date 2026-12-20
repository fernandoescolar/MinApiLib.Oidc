// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.EntityFramework;

/// <summary>What a SCIM attribute is in an entity.</summary>
internal sealed record ScimAttributeEntry<T>(
    ScimAttributeKind Kind,
    LambdaExpression? Selector = null,
    LambdaExpression? Normalized = null,
    Func<ScimComparison, CancellationToken, Task<Expression<Func<T, bool>>>>? Resolve = null);
