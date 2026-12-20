// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Tokens;

/// <summary>
/// Builds the token issuance events of the token endpoint.
/// </summary>
internal static class TokenEndpointTokenIssuedEvents
{
    /// <summary>
    /// Creates the event for the tokens of a successful token response.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <param name="request">The validated token request.</param>
    public static TokenIssuedSuccessEvent ToTokenIssuedSuccessEvent(this TokenResponse response, TokenRequestValidationResult request)
    {
        var grantType = request.ValidatedRequest.GrantType;

        string? scopes;
        if (grantType == OidcConstants.GrantTypes.RefreshToken)
        {
            scopes = request.ValidatedRequest.RefreshToken?.AccessToken.Scopes.ToSpaceSeparatedString();
        }
        else if (grantType == OidcConstants.GrantTypes.AuthorizationCode)
        {
            scopes = request.ValidatedRequest.AuthorizationCode?.RequestedScopes.ToSpaceSeparatedString();
        }
        else
        {
            scopes = request.ValidatedRequest.ValidatedResources?.RawScopeValues.ToSpaceSeparatedString();
        }

        var tokens = new List<TokenIssuedSuccessEvent.Token>();
        if (response.IdentityToken != null)
        {
            tokens.Add(new TokenIssuedSuccessEvent.Token(OidcConstants.TokenTypes.IdentityToken, response.IdentityToken));
        }
        if (response.RefreshToken != null)
        {
            tokens.Add(new TokenIssuedSuccessEvent.Token(OidcConstants.TokenTypes.RefreshToken, response.RefreshToken));
        }
        if (response.AccessToken != null)
        {
            tokens.Add(new TokenIssuedSuccessEvent.Token(OidcConstants.TokenTypes.AccessToken, response.AccessToken));
        }

        return new TokenIssuedSuccessEvent
        {
            ClientId = request.ValidatedRequest.Client.ClientId,
            ClientName = request.ValidatedRequest.Client.ClientName,
            Endpoint = EndpointNames.Token,
            SubjectId = request.ValidatedRequest.Subject?.GetSubjectId(),
            GrantType = grantType,
            Scopes = scopes,
            Tokens = tokens,
        };
    }

    /// <summary>
    /// Creates the event for a token request that failed.
    /// </summary>
    /// <param name="result">The result of validating the request.</param>
    public static TokenIssuedFailureEvent ToTokenIssuedFailureEvent(this TokenRequestValidationResult result)
    {
        var evt = new TokenIssuedFailureEvent
        {
            Endpoint = EndpointNames.Token,
            Error = result.Error,
            ErrorDescription = result.ErrorDescription,
        };

        if (result.ValidatedRequest != null)
        {
            evt.ClientId = result.ValidatedRequest.Client.ClientId;
            evt.ClientName = result.ValidatedRequest.Client.ClientName;
            evt.GrantType = result.ValidatedRequest.GrantType;
            evt.Scopes = result.ValidatedRequest.RequestedScopes?.ToSpaceSeparatedString();

            if (result.ValidatedRequest.Subject != null && result.ValidatedRequest.Subject.Identity?.IsAuthenticated == true)
            {
                evt.SubjectId = result.ValidatedRequest.Subject.GetSubjectId();
            }
        }

        return evt;
    }
}
