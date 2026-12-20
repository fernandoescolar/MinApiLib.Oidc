// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetVerifyEmailPage;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromQuery] string? UserId,
    [FromQuery] string? Token,
    [FromQuery] string? Email,
    [FromQuery] string? ReturnUrl,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] IEventService Events,
    [FromServices] FlowPageRenderer Pages);
