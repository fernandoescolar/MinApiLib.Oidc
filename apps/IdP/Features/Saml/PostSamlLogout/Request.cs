// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostSamlLogout;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm(Name = "SAMLRequest")] string? SamlRequest,
    [FromForm(Name = "SAMLResponse")] string? SamlResponse,
    [FromForm] string? RelayState,
    [FromServices] SamlLogout Logout,
    [FromServices] FlowPageRenderer Pages,
    [FromServices] IEventService Events);
