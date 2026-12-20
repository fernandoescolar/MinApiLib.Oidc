// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RemoveClientSecret;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string ClientId,
    [FromRoute] string Id,
    [FromServices] OidcServerMongoContext Db,
    [FromServices] IEventService Events);
