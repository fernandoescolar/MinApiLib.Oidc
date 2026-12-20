// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.ListResources;

internal readonly record struct Request<TProvider>(
    HttpContext HttpContext,
    [FromServices] TProvider Provider,
    [FromQuery] string? Filter,
    [FromQuery] int? StartIndex,
    [FromQuery] int? Count,
    [FromQuery] string? SortBy,
    [FromQuery] string? SortOrder,
    [FromQuery] string? Attributes,
    [FromQuery] string? ExcludedAttributes)
    where TProvider : class, IScimResourceProvider;
