// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLoginPage;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromQuery] string? ReturnUrl,
    [FromQuery] string? Error,
    [FromQuery] string? Message,
    [FromServices] LoginRenderer Renderer,
    [FromServices] IOidcServerInteractionService Interaction);
