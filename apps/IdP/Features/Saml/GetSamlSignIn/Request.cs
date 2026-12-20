// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlSignIn;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromServices] SamlSignIn SignIn,
    [FromServices] FlowPageRenderer Pages,
    [FromServices] IEventService Events);
