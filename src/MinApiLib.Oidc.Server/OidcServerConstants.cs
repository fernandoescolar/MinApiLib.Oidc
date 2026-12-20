// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server;

public static class OidcServerConstants
{
    public const string LocalIdentityProvider = "local";
    public const string DefaultCookieAuthenticationScheme = "idsrv";
    public const string SignoutScheme = "idsrv";
    public const string ExternalCookieAuthenticationScheme = "idsrv.external";
    public const string DefaultCheckSessionCookieName = "idsrv.session";
    public const string AccessTokenAudience = "{0}resources";

    public const string JwtRequestClientKey = "idsrv.jwtrequesturi.client";

    /// <summary>
    /// Constants for local OidcServer access token authentication.
    /// </summary>
    public static class LocalApi
    {
        /// <summary>
        /// The authentication scheme when using the AddLocalApi helper.
        /// </summary>
        public const string AuthenticationScheme = "OidcServerAccessToken";

        /// <summary>
        /// The API scope name when using the AddLocalApiAuthentication helper.
        /// </summary>
        public const string ScopeName = "OidcServerApi";

        /// <summary>
        /// The authorization policy name when using the AddLocalApiAuthentication helper.
        /// </summary>
        public const string PolicyName = AuthenticationScheme;
    }

    public static class ProtocolTypes
    {
        public const string OpenIdConnect = "oidc";

        /// <summary>Plain OAuth 2.0 or 2.1: authorization without identity, so without the <c>openid</c> scope.</summary>
        public const string OAuth = "oauth";

        public const string WsFederation = "wsfed";
        public const string Saml2p = "saml2p";
    }

    /// <summary>
    /// Names of the protocol endpoints, as used by <c>EndpointsOptions</c> and by
    /// <c>MapOidcServer().ForEndpoint(name)</c>.
    /// </summary>
    public static class EndpointNames
    {
        public const string Authorize = "Authorize";
        public const string Token = "Token";
        public const string DeviceAuthorization = "DeviceAuthorization";
        public const string Discovery = "Discovery";
        public const string Introspection = "Introspection";
        public const string Revocation = "Revocation";
        public const string EndSession = "Endsession";
        public const string CheckSession = "Checksession";
        public const string UserInfo = "Userinfo";
        public const string Nonce = "Nonce";
        public const string PushedAuthorization = "PushedAuthorization";
    }

    public static class TokenTypes
    {
        public const string IdentityToken = "id_token";
        public const string AccessToken = "access_token";
        public const string LogoutToken = "logout_token";
    }

    public static class ClaimValueTypes
    {
        public const string Json = "json";
    }

    public static class ParsedSecretTypes
    {
        public const string NoSecret = "NoSecret";
        public const string SharedSecret = "SharedSecret";
        public const string X509Certificate = "X509Certificate";
        public const string JwtBearer = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";
    }

    public static class SecretTypes
    {
        public const string SharedSecret = "SharedSecret";
        public const string X509CertificateThumbprint = "X509Thumbprint";
        public const string X509CertificateName = "X509Name";
        public const string X509CertificateBase64 = "X509CertificateBase64";
        public const string JsonWebKey = "JWK";

        /// <summary>
        /// A symmetric key for <c>client_secret_jwt</c>. Unlike a shared secret it cannot be stored hashed, because the
        /// server computes the same HMAC as the client.
        /// </summary>
        public const string SymmetricKey = "SymmetricKey";
    }

    public static class ProfileDataCallers
    {
        public const string UserInfoEndpoint = "UserInfoEndpoint";
        public const string ClaimsProviderIdentityToken = "ClaimsProviderIdentityToken";
        public const string ClaimsProviderAccessToken = "ClaimsProviderAccessToken";
    }

    public static class ProfileIsActiveCallers
    {
        public const string AuthorizeEndpoint = "AuthorizeEndpoint";
        public const string IdentityTokenValidation = "IdentityTokenValidation";
        public const string AccessTokenValidation = "AccessTokenValidation";
        public const string ExtensionGrantValidation = "ExtensionGrantValidation";
        public const string RefreshTokenValidation = "RefreshTokenValidation";
        public const string AuthorizationCodeValidation = "AuthorizationCodeValidation";
        public const string UserInfoRequestValidation = "UserInfoRequestValidation";
        public const string DeviceCodeValidation = "DeviceCodeValidation";
        public const string ResourceOwnerValidation = "ResourceOwnerValidation";
        public const string TokenExchangeValidation = "TokenExchangeValidation";
        public const string JwtBearerValidation = "JwtBearerValidation";
    }

    /// <summary>
    /// ML-DSA (FIPS 204), the signatures that a quantum computer cannot forge. They need .NET 10 or later over a
    /// cryptographic library that has them: OpenSSL 3.5, or a recent Windows.
    /// </summary>
    public static readonly IEnumerable<string> PostQuantumSigningAlgorithms = new List<string>
    {
        SecurityAlgorithms.MlDsa44,
        SecurityAlgorithms.MlDsa65,
        SecurityAlgorithms.MlDsa87
    };

    /// <summary>
    /// The algorithms the server signs with and accepts. They have <see cref="PostQuantumSigningAlgorithms"/> only where the
    /// platform supports them.
    /// </summary>
    public static readonly IEnumerable<string> SupportedSigningAlgorithms = new List<string>
    {
        SecurityAlgorithms.RsaSha256,
        SecurityAlgorithms.RsaSha384,
        SecurityAlgorithms.RsaSha512,

        SecurityAlgorithms.RsaSsaPssSha256,
        SecurityAlgorithms.RsaSsaPssSha384,
        SecurityAlgorithms.RsaSsaPssSha512,

        SecurityAlgorithms.EcdsaSha256,
        SecurityAlgorithms.EcdsaSha384,
        SecurityAlgorithms.EcdsaSha512
    }.Concat(MLDsa.IsSupported ? PostQuantumSigningAlgorithms : []).ToList();

    /// <summary>The HMAC algorithms accepted in <c>client_secret_jwt</c> assertions, and nowhere else.</summary>
    public static readonly IEnumerable<string> SupportedSymmetricSigningAlgorithms = new List<string>
    {
        SecurityAlgorithms.HmacSha256,
        SecurityAlgorithms.HmacSha384,
        SecurityAlgorithms.HmacSha512
    };

    public enum RsaSigningAlgorithm
    {
        RS256,
        RS384,
        RS512,

        PS256,
        PS384,
        PS512
    }

    public enum ECDsaSigningAlgorithm
    {
        ES256,
        ES384,
        ES512
    }

    public static class StandardScopes
    {
        /// <summary>REQUIRED. Informs the Authorization Server that the Client is making an OpenID Connect request. If the <c>openid</c> scope value is not present, the behavior is entirely unspecified.</summary>
        public const string OpenId = "openid";
        /// <summary>OPTIONAL. This scope value requests access to the End-User's default profile Claims, which are: <c>name</c>, <c>family_name</c>, <c>given_name</c>, <c>middle_name</c>, <c>nickname</c>, <c>preferred_username</c>, <c>profile</c>, <c>picture</c>, <c>website</c>, <c>gender</c>, <c>birthdate</c>, <c>zoneinfo</c>, <c>locale</c>, and <c>updated_at</c>.</summary>
        public const string Profile = "profile";
        /// <summary>OPTIONAL. This scope value requests access to the <c>email</c> and <c>email_verified</c> Claims.</summary>
        public const string Email = "email";
        /// <summary>OPTIONAL. This scope value requests access to the <c>address</c> Claim.</summary>
        public const string Address = "address";
        /// <summary>OPTIONAL. This scope value requests access to the <c>phone_number</c> and <c>phone_number_verified</c> Claims.</summary>
        public const string Phone = "phone";
        /// <summary>This scope value requests that an OAuth 2.0 Refresh Token be issued. Only valid for Authorization Code and Hybrid flows.</summary>
        public const string OfflineAccess = "offline_access";
    }

    public static class PersistedGrantTypes
    {
        public const string AuthorizationCode = "authorization_code";
        public const string ReferenceToken = "reference_token";
        public const string RefreshToken = "refresh_token";
        public const string UserConsent = "user_consent";
        public const string DeviceCode = "device_code";
        public const string UserCode = "user_code";
        public const string AuthorizationNonce = "authorization_nonce";
        public const string PushedAuthorizationRequest = "pushed_authorization_request";
    }

    public static class UserCodeTypes
    {
        public const string Numeric = "Numeric";
    }

    public static class HttpClients
    {
        public const int DefaultTimeoutSeconds = 10;
        public const string JwtRequestUriHttpClient = "OidcServer:JwtRequestUriClient";
        public const string BackChannelLogoutHttpClient = "OidcServer:BackChannelLogoutClient";
        public const string TrustedIssuerKeysHttpClient = "OidcServer:TrustedIssuerKeysClient";
    }

    public static class NonceAuthorization
    {
        public const string AcrValue = GrantType.NoncePattern;
        public const string NonceTokenParameter = "login_hint_token";
    }

    public static class NonceRequest
    {
        public const string Token = "token";
    }
}
