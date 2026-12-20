// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostForgotPasswordForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? Email,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] AccountEmails Emails,
    [FromServices] FlowPageRenderer Pages);
