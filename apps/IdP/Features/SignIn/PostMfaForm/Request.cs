// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostMfaForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? Code,
    [FromForm] bool? Recovery,
    [FromServices] MfaState Mfa,
    [FromServices] SignInGate Gate,
    [FromServices] IReplayCache Used,
    [FromServices] TimeProvider Time,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] IIdPDatabase Db,
    [FromServices] IEventService Events,
    [FromServices] IOidcServerInteractionService Interaction,
    [FromServices] FlowPageRenderer Pages);
