// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateLdapAccount;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] RequestBody Body,
    [FromServices] IIdPDatabase Db,
    [FromServices] LdapNames Names,
    [FromServices] IEventService Events);

public sealed record RequestBody(string? Name, DateTime? ExpiresAt);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.Name).NotEmpty().MaximumLength(64).Matches("^[a-z0-9][a-z0-9._-]*$").WithMessage("The name may only have lower-case letters, digits, '.', '-' and '_', and starts with a letter or a digit.");
        RuleFor(x => x.Body.ExpiresAt).Must(expires => expires == null || expires.Value.ToUniversalTime() > DateTime.UtcNow).WithMessage("The expiration must be in the future.");
    }
}
