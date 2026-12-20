// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlLogoutNext;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromServices] SamlLogout Logout,
    [FromServices] FlowPageRenderer Pages,
    [FromServices] IEventService Events);
