// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RegisterPasskey;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] RequestBody Body,
    [FromServices] IPasskeyHandler<IdPUser> Passkeys,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] PasskeyState State,
    [FromServices] IEventService Events);

/// <summary>The credential is the JSON the browser got from WebAuthn. Without a name, the passkey is named after its date.</summary>
public sealed record RequestBody(string? Credential, string? Name);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.Credential).NotEmpty();
    }
}
