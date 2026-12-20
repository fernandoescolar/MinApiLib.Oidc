// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SendUserEmailVerification;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Id,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] AccountEmails Emails,
    [FromServices] IEventService Events);
