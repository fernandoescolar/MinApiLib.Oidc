// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Models;

public static class GrantType
{
    /// <summary>
    /// The implicit grant (<c>response_type</c> <c>id_token</c>, <c>id_token token</c> or <c>token</c>). Deprecated
    /// by OAuth 2.1 and RFC 9700: it only works for clients with <see cref="Client.AllowImplicitFlow"/> set.
    /// </summary>
    public const string Implicit = "implicit";

    /// <summary>
    /// The resource owner password credentials grant (<c>grant_type=password</c>). Deprecated by OAuth 2.1 and
    /// RFC 9700: it only works for clients with <see cref="Client.AllowResourceOwnerPasswordFlow"/> set.
    /// </summary>
    public const string ResourceOwnerPassword = "password";

    public const string Hybrid = "hybrid";
    public const string AuthorizationCode = "authorization_code";
    public const string ClientCredentials = "client_credentials";
    public const string DeviceFlow = "urn:ietf:params:oauth:grant-type:device_code";

    /// <summary>
    /// The token exchange grant (RFC 8693): the client presents a <c>subject_token</c>, and optionally an
    /// <c>actor_token</c>, and gets an access token for the subject.
    /// </summary>
    public const string TokenExchange = "urn:ietf:params:oauth:grant-type:token-exchange";
    /// <summary>
    /// JWT bearer authorization grant (RFC 7523 section 2.1): a JWT of a trusted issuer is the grant.
    /// </summary>
    public const string JwtBearer = "urn:ietf:params:oauth:grant-type:jwt-bearer";
    public const string NoncePattern = "urn:auth:nonce";
}
