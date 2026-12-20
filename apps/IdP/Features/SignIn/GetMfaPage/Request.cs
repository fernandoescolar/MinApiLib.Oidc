// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetMfaPage;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromServices] MfaState Mfa,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] FlowPageRenderer Pages);
