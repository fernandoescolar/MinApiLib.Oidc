// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateScimToken;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] RequestBody Body,
    [FromServices] IdPMongoContext Db,
    [FromServices] IEventService Events);

/// <summary>Without an expiration the token is valid until it is revoked.</summary>
public sealed record RequestBody(string? Name, DateTime? ExpiresAt);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Body.ExpiresAt).Must(expires => expires == null || expires.Value.ToUniversalTime() > DateTime.UtcNow).WithMessage("The expiration must be in the future.");
    }
}
