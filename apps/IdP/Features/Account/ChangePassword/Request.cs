// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.ChangePassword;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] RequestBody Body,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] SignInGate Gate,
    [FromServices] UserTokens Tokens,
    [FromServices] IEventService Events);

/// <summary>The current password is needed only when the user has one.</summary>
public sealed record RequestBody(string? CurrentPassword, string? NewPassword);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.NewPassword).NotEmpty();
    }
}
