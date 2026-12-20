// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetExternalChallenge;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromQuery] string? Scheme,
    [FromQuery] string? ReturnUrl,
    [FromQuery] string? Mode,
    [FromQuery] string? Token,
    [FromServices] ExternalLink Links,
    [FromServices] IAuthenticationSchemeProvider Schemes,
    [FromServices] IOidcServerInteractionService Interaction);
