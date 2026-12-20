// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetResetPasswordPage;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromQuery] string? UserId,
    [FromQuery] string? Token,
    [FromServices] FlowPageRenderer Pages);
