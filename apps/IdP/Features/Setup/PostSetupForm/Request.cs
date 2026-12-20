// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostSetupForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? Code,
    [FromForm] string? Username,
    [FromForm] string? Email,
    [FromForm] string? Password,
    [FromForm] string? ConfirmPassword,
    [FromServices] AdminSetup Setup,
    [FromServices] SetupAttempts Attempts,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] IIdPDatabase Db,
    [FromServices] IEventService Events,
    [FromServices] FlowPageRenderer Pages);
