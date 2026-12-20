// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLogoutPage;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromQuery] string? LogoutId,
    [FromServices] IOidcServerInteractionService Interaction,
    [FromServices] IEventService Events,
    [FromServices] SamlLogout Saml,
    [FromServices] FlowPageRenderer Pages);
