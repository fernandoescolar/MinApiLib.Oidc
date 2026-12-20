// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Configuration;

/// <summary>
///
/// </summary>
public class InputLengthRestrictions
{
    private const int Default = 100;

    /// <summary>
    /// Max length for client_id
    /// </summary>
    public int ClientId { get; set; } = Default;

    /// <summary>
    /// Max length for external client secrets
    /// </summary>
    public int ClientSecret { get; set; } = Default;

    /// <summary>
    /// Max length for scope
    /// </summary>
    public int Scope { get; set; } = 300;

    /// <summary>
    /// Max length for redirect_uri
    /// </summary>
    public int RedirectUri { get; set; } = 400;

    /// <summary>
    /// Max length for nonce
    /// </summary>
    public int Nonce { get; set; } = 300;

    /// <summary>
    /// Max length for ui_locale
    /// </summary>
    public int UiLocale { get; set; } = Default;

    /// <summary>
    /// Max length for login_hint
    /// </summary>
    public int LoginHint { get; set; } = Default;

    /// <summary>
    /// Max length for login_hint
    /// </summary>
    public int LoginHintToken { get; set; } = 300;

    /// <summary>
    /// Max length for acr_values
    /// </summary>
    public int AcrValues { get; set; } = 300;

    /// <summary>
    /// Max length for state. The value is reflected into redirects, so it is bounded to keep
    /// Location headers and cookies within server limits. Defaults to 4000.
    /// </summary>
    public int State { get; set; } = 4000;

    /// <summary>
    /// Max length for the user name of the password grant
    /// </summary>
    public int UserName { get; set; } = Default;

    /// <summary>
    /// Max length for the password of the password grant
    /// </summary>
    public int Password { get; set; } = Default;

    /// <summary>
    /// Max length for grant_type
    /// </summary>
    public int GrantType { get; set; } = Default;

    /// <summary>
    /// Max length for CSP reports
    /// </summary>
    public int CspReport { get; set; } = 2000;

    /// <summary>
    /// Max length for external identity provider name
    /// </summary>
    public int IdentityProvider { get; set; } = Default;

    /// <summary>
    /// Max length for external identity provider errors
    /// </summary>
    public int ExternalError { get; set; } = Default;

    /// <summary>
    /// Max length for authorization codes
    /// </summary>
    public int AuthorizationCode { get; set; } = Default;

    /// <summary>
    /// Max length for device codes
    /// </summary>
    public int DeviceCode { get; set; } = Default;

    /// <summary>
    /// Max length for refresh tokens
    /// </summary>
    public int RefreshToken { get; set; } = Default;

    /// <summary>
    /// Max length for token handles
    /// </summary>
    public int TokenHandle { get; set; } = Default;

    /// <summary>
    /// Max length for JWTs
    /// </summary>
    public int Jwt { get; set; } = 51200;

    /// <summary>
    /// Max length for a resource indicator (RFC 8707)
    /// </summary>
    public int ResourceIndicator { get; set; } = 512;

    /// <summary>
    /// Max length for an audience value of a token exchange request (RFC 8693)
    /// </summary>
    public int Audience { get; set; } = 512;

    /// <summary>
    /// Min length for the code challenge
    /// </summary>
    public int CodeChallengeMinLength { get; } = 43;

    /// <summary>
    /// Max length for the code challenge
    /// </summary>
    public int CodeChallengeMaxLength { get; } = 128;

    /// <summary>
    /// Min length for the code verifier
    /// </summary>
    public int CodeVerifierMinLength { get; } = 43;

    /// <summary>
    /// Max length for the code verifier
    /// </summary>
    public int CodeVerifierMaxLength { get; } = 128;
}
