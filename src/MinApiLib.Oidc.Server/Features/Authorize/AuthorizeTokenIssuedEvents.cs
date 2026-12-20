// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Authorize;

/// <summary>
/// Builds the token issuance events of the authorize endpoint.
/// </summary>
internal static class AuthorizeTokenIssuedEvents
{
    /// <summary>
    /// Creates the event for the tokens of a successful authorize response.
    /// </summary>
    /// <param name="response">The response.</param>
    public static TokenIssuedSuccessEvent ToTokenIssuedSuccessEvent(this AuthorizeResponse response)
    {
        var tokens = new List<TokenIssuedSuccessEvent.Token>();
        if (response.IdentityToken != null)
        {
            tokens.Add(new TokenIssuedSuccessEvent.Token(OidcConstants.TokenTypes.IdentityToken, response.IdentityToken));
        }
        if (response.Code != null)
        {
            tokens.Add(new TokenIssuedSuccessEvent.Token(OidcConstants.ResponseTypes.Code, response.Code));
        }
        if (response.AccessToken != null)
        {
            tokens.Add(new TokenIssuedSuccessEvent.Token(OidcConstants.TokenTypes.AccessToken, response.AccessToken));
        }

        return new TokenIssuedSuccessEvent
        {
            ClientId = response.Request.ClientId,
            ClientName = response.Request.Client.ClientName,
            RedirectUri = response.RedirectUri,
            Endpoint = EndpointNames.Authorize,
            SubjectId = response.Request.Subject.GetSubjectId(),
            Scopes = response.Scope,
            GrantType = response.Request.GrantType,
            Tokens = tokens,
        };
    }

    /// <summary>
    /// Creates the event for an authorize request that failed.
    /// </summary>
    /// <param name="request">The request, when it was validated far enough to know it.</param>
    /// <param name="error">The error.</param>
    /// <param name="description">The error description.</param>
    public static TokenIssuedFailureEvent ToTokenIssuedFailureEvent(this ValidatedAuthorizeRequest? request, string error, string? description)
    {
        var evt = new TokenIssuedFailureEvent
        {
            Endpoint = EndpointNames.Authorize,
            Error = error,
            ErrorDescription = description,
        };

        if (request != null)
        {
            evt.ClientId = request.ClientId;
            evt.ClientName = request.Client?.ClientName;
            evt.RedirectUri = request.RedirectUri;
            evt.Scopes = request.RequestedScopes?.ToSpaceSeparatedString();
            evt.GrantType = request.GrantType;

            if (request.Subject != null && request.Subject.Identity?.IsAuthenticated == true)
            {
                evt.SubjectId = request.Subject?.GetSubjectId();
            }
        }

        return evt;
    }
}
