// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostResetPasswordForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? UserId,
    [FromForm] string? Token,
    [FromForm] string? Password,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] UserTokens Tokens,
    [FromServices] IEventService Events,
    [FromServices] FlowPageRenderer Pages);
