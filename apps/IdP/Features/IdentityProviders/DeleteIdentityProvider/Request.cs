// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteIdentityProvider;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Alias,
    [FromServices] IdPMongoContext Db,
    [FromServices] DynamicSchemeManager Schemes,
    [FromServices] IEventService Events);
