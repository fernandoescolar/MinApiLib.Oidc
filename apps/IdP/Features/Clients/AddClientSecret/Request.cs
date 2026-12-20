// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.AddClientSecret;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string ClientId,
    [FromBody] RequestBody Body,
    [FromServices] IIdPDatabase Db,
    [FromServices] SymmetricKeys Keys,
    [FromServices] IEventService Events);

/// <summary>
/// Everything is optional: without a value, a random secret is generated. The type is <c>SharedSecret</c>, the default,
/// <c>SymmetricKey</c> for <c>client_secret_jwt</c>, or <c>JWK</c> or <c>X509CertificateBase64</c> for the public key of the
/// client, which needs a value.
/// </summary>
public sealed record RequestBody(string? Description, DateTime? Expiration, string? Value, string? Type = null);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.Type)
            .Must(type => type is null or OidcServerConstants.SecretTypes.SharedSecret or OidcServerConstants.SecretTypes.SymmetricKey || PublicKey.IsType(type))
            .WithName("type")
            .WithMessage("The type is SharedSecret, SymmetricKey, JWK or X509CertificateBase64.");
        RuleFor(x => x.Body.Value)
            .Must(value => string.IsNullOrEmpty(value) || Encoding.UTF8.GetByteCount(value) >= SymmetricKeys.MinimumLength)
            .When(x => x.Body.Type == OidcServerConstants.SecretTypes.SymmetricKey)
            .WithName("value")
            .WithMessage($"A symmetric key has at least {SymmetricKeys.MinimumLength} bytes.");
        RuleFor(x => x.Body.Value)
            .Custom((value, context) =>
            {
                if (PublicKey.Read(context.InstanceToValidate.Body.Type!, value).Error is { } error)
                {
                    context.AddFailure("value", error);
                }
            })
            .When(x => PublicKey.IsType(x.Body.Type));
    }
}
