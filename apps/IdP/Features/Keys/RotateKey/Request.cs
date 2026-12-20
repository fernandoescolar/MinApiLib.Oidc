// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RotateKey;

public readonly record struct Request(HttpContext HttpContext, [FromBody] Body Body, [FromServices] ISigningKeyManager Manager, [FromServices] IEventService Events);

/// <param name="Algorithm">One of the algorithms the server signs with.</param>
public sealed record Body(string? Algorithm);
