// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateIdentityProvider;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] RequestBody Body,
    [FromServices] IdPMongoContext Db,
    [FromServices] DynamicSchemeManager Schemes,
    [FromServices] IEventService Events);

/// <summary>What is left out takes the default of a new provider.</summary>
public sealed record RequestBody(string? Alias, string? DisplayName, bool? Enabled, string? Authority, string? ClientId, string? ClientSecret, List<string>? Scopes,
    bool? GetClaimsFromUserInfoEndpoint, bool? UsePkce, bool? AutoProvision, bool? TrustEmail, bool? ShowOnLoginPage, int? Order);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.Alias).Must(IdentityProviderDocument.IsValidAlias).WithMessage("The alias may only have letters, digits, - and _.");
        RuleFor(x => x.Body.DisplayName).NotEmpty();
        RuleFor(x => x.Body.ClientId).NotEmpty();
        RuleFor(x => x.Body.Authority).Must(IdentityProviderDocument.IsValidAuthority).WithMessage(IdentityProviderDocument.AuthorityMessage);
    }
}
