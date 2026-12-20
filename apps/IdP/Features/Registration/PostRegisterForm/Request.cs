// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostRegisterForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? Username,
    [FromForm] string? Email,
    [FromForm] string? Password,
    [FromForm] string? FirstName,
    [FromForm] string? LastName,
    [FromForm] string? ReturnUrl,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] IdPMongoContext Db,
    [FromServices] IEventService Events,
    [FromServices] AccountEmails Emails,
    [FromServices] IOidcServerInteractionService Interaction,
    [FromServices] IOptions<IdPOptions> Options,
    [FromServices] FlowPageRenderer Pages);
