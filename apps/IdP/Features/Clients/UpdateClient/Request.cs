// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateClient;

/// <summary>The body is the client model of the server, read as it is: the handler validates it.</summary>
public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string ClientId,
    [FromBody] JsonElement Body,
    [FromServices] OidcServerMongoContext Db,
    [FromServices] IClientConfigurationValidator Validator,
    [FromServices] IEventService Events);
