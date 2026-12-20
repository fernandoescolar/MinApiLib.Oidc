// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RenamePasskey;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Id,
    [FromBody] RequestBody Body,
    [FromServices] UserManager<IdPUser> Users);

public sealed record RequestBody(string? Name);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.Name).NotEmpty();
    }
}
