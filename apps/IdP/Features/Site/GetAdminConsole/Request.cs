// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetAdminConsole;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromServices] IAntiforgery Antiforgery,
    [FromServices] IOptions<IdPOptions> Options,
    [FromServices] IIssuerNameService Issuer,
    [FromServices] AdminAccess Access,
    [FromServices] SpaPages Spa,
    [FromServices] FlowPageRenderer Pages);
