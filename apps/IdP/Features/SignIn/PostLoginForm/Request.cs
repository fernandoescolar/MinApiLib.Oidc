// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostLoginForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? Username,
    [FromForm] string? Password,
    [FromForm] string? ReturnUrl,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] DirectoryUsers Directories,
    [FromServices] IIdPDatabase Db,
    [FromServices] IEventService Events,
    [FromServices] IOidcServerInteractionService Interaction,
    [FromServices] IOptions<IdPOptions> Options,
    [FromServices] MfaState Mfa,
    [FromServices] SignInGate Gate,
    [FromServices] LoginRenderer Renderer);
