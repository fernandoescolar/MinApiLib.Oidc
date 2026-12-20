// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.ReplaceResource;

// The body is read in HandleAsync, not bound with [FromBody], so that a body that is not JSON gets a SCIM error.
internal readonly record struct Request<TProvider>(
    HttpContext HttpContext,
    [FromServices] TProvider Provider,
    [FromRoute] string Id)
    where TProvider : class, IScimResourceProvider;
