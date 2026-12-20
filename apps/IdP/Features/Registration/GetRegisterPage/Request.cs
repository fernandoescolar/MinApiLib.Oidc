// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetRegisterPage;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromQuery] string? ReturnUrl,
    [FromServices] IOptions<IdPOptions> Options,
    [FromServices] FlowPageRenderer Pages);
