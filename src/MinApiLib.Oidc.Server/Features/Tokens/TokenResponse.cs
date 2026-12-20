// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Tokens;

/// <summary>
/// Models a token response
/// </summary>
public class TokenResponse
{
    /// <summary>
    /// Gets or sets the identity token.
    /// </summary>
    /// <value>
    /// The identity token.
    /// </value>
    public string? IdentityToken { get; set; }

    /// <summary>
    /// Gets or sets the access token.
    /// </summary>
    /// <value>
    /// The access token.
    /// </value>
    public string AccessToken { get; set; } = default!;

    /// <summary>
    /// Gets or sets the access token type: <c>Bearer</c>, or <c>DPoP</c> for a DPoP-bound token (RFC 9449 section 5).
    /// </summary>
    public string AccessTokenType { get; set; } = OidcConstants.TokenResponse.BearerTokenType;

    /// <summary>
    /// Gets or sets the access token lifetime.
    /// </summary>
    /// <value>
    /// The access token lifetime.
    /// </value>
    public int AccessTokenLifetime { get; set; }

    /// <summary>
    /// Gets or sets the refresh token.
    /// </summary>
    /// <value>
    /// The refresh token.
    /// </value>
    public string? RefreshToken { get; set; }

    /// <summary>
    /// Gets or sets the scope.
    /// </summary>
    /// <value>
    /// The scope.
    /// </value>
    public string? Scope { get; set; }

    /// <summary>
    /// Gets or sets the type identifier of the issued token (<c>issued_token_type</c>, RFC 8693 section 2.2.1), set for
    /// token exchange responses.
    /// </summary>
    public string? IssuedTokenType { get; set; }

    /// <summary>
    /// Gets or sets the custom entries.
    /// </summary>
    /// <value>
    /// The custom entries.
    /// </value>
    public Dictionary<string, object>? Custom { get; set; } = new Dictionary<string, object>();
}
