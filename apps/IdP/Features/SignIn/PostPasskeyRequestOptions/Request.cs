// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostPasskeyRequestOptions;

public readonly record struct Request(
    HttpContext HttpContext,
    // Not read: binding a form makes the endpoint check the antiforgery token.
    IFormCollection Form,
    [FromServices] IPasskeyHandler<IdPUser> Passkeys,
    [FromServices] PasskeyState State);
