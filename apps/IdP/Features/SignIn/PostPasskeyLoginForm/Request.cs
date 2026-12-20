// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostPasskeyLoginForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? Credential,
    [FromForm] string? ReturnUrl,
    [FromServices] IPasskeyHandler<IdPUser> Passkeys,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] IdPMongoContext Db,
    [FromServices] IEventService Events,
    [FromServices] PasskeyState State,
    [FromServices] IOidcServerInteractionService Interaction,
    [FromServices] LoginRenderer Renderer);
