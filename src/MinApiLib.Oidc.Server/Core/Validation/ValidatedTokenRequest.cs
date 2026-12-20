// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Validation;

/// <summary>
/// Models a validated request to the token endpoint.
/// </summary>
public class ValidatedTokenRequest : ValidatedRequest
{
    /// <summary>
    /// Gets or sets the type of the grant.
    /// </summary>
    /// <value>
    /// The type of the grant.
    /// </value>
    public string GrantType { get; set; } = default!;

    /// <summary>
    /// Gets or sets the user name of a password grant request.
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Gets or sets the scopes.
    /// </summary>
    /// <value>
    /// The scopes.
    /// </value>
    public IEnumerable<string> RequestedScopes { get; set; } = default!;

    /// <summary>
    /// Gets or sets the resource indicators (RFC 8707) that determine the audience of the access token.
    /// </summary>
    public IEnumerable<string>? RequestedResourceIndicators { get; set; }

    /// <summary>
    /// Gets or sets the JWK thumbprint of the DPoP proof key (RFC 9449), or <c>null</c> when no proof was sent.
    /// The issued access token is bound to this key.
    /// </summary>
    public string? DPoPKeyThumbprint { get; set; }

    /// <summary>
    /// Gets or sets the refresh token.
    /// </summary>
    /// <value>
    /// The refresh token.
    /// </value>
    public RefreshToken? RefreshToken { get; set; }

    /// <summary>
    /// Gets or sets the refresh token handle.
    /// </summary>
    /// <value>
    /// The refresh token handle.
    /// </value>
    public string? RefreshTokenHandle { get; set; }

    /// <summary>
    /// Gets or sets the authorization code.
    /// </summary>
    /// <value>
    /// The authorization code.
    /// </value>
    public AuthorizationCode? AuthorizationCode { get; set; }

    /// <summary>
    /// Gets or sets the authorization code handle.
    /// </summary>
    /// <value>
    /// The authorization code handle.
    /// </value>
    public string? AuthorizationCodeHandle { get; set; }

    /// <summary>
    /// Gets or sets the code verifier.
    /// </summary>
    /// <value>
    /// The code verifier.
    /// </value>
    public string? CodeVerifier { get; set; }

    /// <summary>
    /// Gets or sets the device code.
    /// </summary>
    /// <value>
    /// The device code.
    /// </value>
    public DeviceCode? DeviceCode { get; set; }

    /// <summary>
    /// Gets or sets the validated token exchange parameters (RFC 8693), for a
    /// <c>urn:ietf:params:oauth:grant-type:token-exchange</c> request.
    /// </summary>
    public ValidatedTokenExchange? TokenExchange { get; set; }

    /// <summary>
    /// Gets or sets the validated assertion (RFC 7523), for a <c>urn:ietf:params:oauth:grant-type:jwt-bearer</c> request.
    /// </summary>
    public ValidatedJwtBearerAssertion? JwtBearerAssertion { get; set; }
}
