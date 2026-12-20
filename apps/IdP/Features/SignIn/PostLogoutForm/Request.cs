// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostLogoutForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? LogoutId,
    [FromServices] IOidcServerInteractionService Interaction,
    [FromServices] IEventService Events,
    [FromServices] SamlLogout Saml,
    [FromServices] FlowPageRenderer Pages);
