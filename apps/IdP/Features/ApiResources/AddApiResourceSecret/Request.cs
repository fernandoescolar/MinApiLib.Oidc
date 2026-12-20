// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.AddApiResourceSecret;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Name,
    [FromBody] RequestBody Body,
    [FromServices] OidcServerMongoContext Db,
    [FromServices] IEventService Events);

/// <summary>Everything is optional: without a value, a random secret is generated.</summary>
public sealed record RequestBody(string? Description, DateTime? Expiration, string? Value);
