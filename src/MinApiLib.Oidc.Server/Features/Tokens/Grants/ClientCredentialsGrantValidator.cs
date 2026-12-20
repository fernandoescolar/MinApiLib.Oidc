// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Tokens.Grants;

/// <summary>
/// Validates <c>client_credentials</c> token requests.
/// </summary>
internal sealed class ClientCredentialsGrantValidator : ITokenRequestGrantValidator
{
    private readonly TokenRequestScopeValidator _scopeValidator;

    public ClientCredentialsGrantValidator(TokenRequestScopeValidator scopeValidator)
    {
        _scopeValidator = scopeValidator;
    }

    public async Task<TokenRequestValidationResult> ValidateAsync(TokenRequestValidationContext context)
    {
        var request = context.Request;

        context.Logger.StartClientCredentialsValidation();

        if (!request.Client.AllowedGrantTypes.ToList().Contains(GrantType.ClientCredentials))
        {
            context.LogError("Client not authorized for client credentials flow, check the AllowedGrantTypes setting", new { clientId = request.Client.ClientId });
            return context.Invalid(OidcConstants.TokenErrors.UnauthorizedClient);
        }

        var scopeError = await _scopeValidator.ValidateAsync(context, ignoreImplicitIdentityScopes: true, ignoreImplicitOfflineAccess: true);
        if (scopeError != null)
        {
            return context.Invalid(scopeError);
        }

        if (request.ValidatedResources.Resources.IdentityResources.Count > 0)
        {
            context.LogError("Client cannot request OpenID scopes in client credentials flow", new { clientId = request.Client.ClientId });
            return context.Invalid(OidcConstants.TokenErrors.InvalidScope);
        }

        if (request.ValidatedResources.Resources.OfflineAccess)
        {
            context.LogError("Client cannot request a refresh token in client credentials flow", new { clientId = request.Client.ClientId });
            return context.Invalid(OidcConstants.TokenErrors.InvalidScope);
        }

        context.Logger.ClientCredentialsValidationSuccess(request.Client.ClientId);
        return context.Valid();
    }
}
