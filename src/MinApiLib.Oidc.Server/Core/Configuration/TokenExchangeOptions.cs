// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Configuration;

/// <summary>
/// Configures the token exchange grant (RFC 8693, <c>urn:ietf:params:oauth:grant-type:token-exchange</c>).
/// </summary>
public class TokenExchangeOptions
{
    /// <summary>
    /// Enables the token exchange grant at the token endpoint and lists it in the discovery document. A client still
    /// needs <see cref="GrantType.TokenExchange"/> in its <see cref="Client.AllowedGrantTypes"/>. Defaults to
    /// <c>true</c>.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The <c>subject_token_type</c> values accepted. Access tokens (JWT or reference) and JWTs are validated as
    /// access tokens of this server, identity tokens as identity tokens of this server. Defaults to
    /// <c>urn:ietf:params:oauth:token-type:access_token</c>, <c>urn:ietf:params:oauth:token-type:jwt</c> and
    /// <c>urn:ietf:params:oauth:token-type:id_token</c>.
    /// </summary>
    public ICollection<string> SubjectTokenTypes { get; set; } = new HashSet<string>
    {
        OidcConstants.TokenTypeIdentifiers.AccessToken,
        OidcConstants.TokenTypeIdentifiers.Jwt,
        OidcConstants.TokenTypeIdentifiers.IdentityToken
    };

    /// <summary>
    /// The <c>actor_token_type</c> values accepted. Defaults to <c>urn:ietf:params:oauth:token-type:access_token</c>
    /// and <c>urn:ietf:params:oauth:token-type:jwt</c>.
    /// </summary>
    public ICollection<string> ActorTokenTypes { get; set; } = new HashSet<string>
    {
        OidcConstants.TokenTypeIdentifiers.AccessToken,
        OidcConstants.TokenTypeIdentifiers.Jwt
    };

    /// <summary>
    /// Requires an <c>actor_token</c> in every token exchange request, so that only delegation is possible and no
    /// impersonation (RFC 8693 section 1.1). Defaults to <c>false</c>.
    /// </summary>
    public bool RequireActorToken { get; set; }
}
