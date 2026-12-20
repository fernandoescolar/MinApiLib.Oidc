// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Tokens;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x2F40, LogLevel.Trace, "Processing token request.")]
    public static partial void ProcessingTokenRequest(this ILogger logger);

    [LoggerMessage(0x2F41, LogLevel.Warning, "Invalid content type for token endpoint")]
    public static partial void InvalidHttpRequestForTokenEndpoint(this ILogger logger);

    [LoggerMessage(0x2F42, LogLevel.Debug, "Start token request.")]
    public static partial void StartTokenRequest(this ILogger logger);

    [LoggerMessage(0x2F43, LogLevel.Trace, "Calling into token request validator: {type}")]
    public static partial void CallingIntoTokenRequestValidator(this ILogger logger, string? type);

    [LoggerMessage(0x2F44, LogLevel.Trace, "Calling into token request response generator: {type}")]
    public static partial void CallingIntoTokenRequestResponseGenerator(this ILogger logger, string? type);

    [LoggerMessage(0x2F45, LogLevel.Debug, "Token request success.")]
    public static partial void TokenRequestSuccess(this ILogger logger);

    [LoggerMessage(0x2F46, LogLevel.Trace, "Refresh token issued for {clientId} / {subjectId}: {token}")]
    public static partial void RefreshTokenIssued(this ILogger logger, string clientId, string subjectId, string token);

    [LoggerMessage(0x6000, LogLevel.Debug, "Start validation of authorization code token request")]
    public static partial void StartAuthorizationCodeValidation(this ILogger logger);

    [LoggerMessage(0x6001, LogLevel.Debug, "Client required a proof key for code exchange. Starting PKCE validation")]
    public static partial void StartPkceValidation(this ILogger logger);

    [LoggerMessage(0x6002, LogLevel.Debug, "Validation of authorization code token request success")]
    public static partial void AuthorizationCodeValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6003, LogLevel.Debug, "Start validation of refresh token request")]
    public static partial void StartRefreshTokenValidation(this ILogger logger);

    [LoggerMessage(0x6004, LogLevel.Debug, "Validation of refresh token request success")]
    public static partial void RefreshTokenValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6007, LogLevel.Debug, "Start validation of custom grant token request")]
    public static partial void StartExtensionGrantValidation(this ILogger logger);

    [LoggerMessage(0x6008, LogLevel.Debug, "Validation of extension grant token request success")]
    public static partial void ExtensionGrantValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6009, LogLevel.Debug, "Start validation of device code request")]
    public static partial void StartDeviceCodeValidation(this ILogger logger);

    [LoggerMessage(0x600A, LogLevel.Debug, "Start client credentials token request validation")]
    public static partial void StartClientCredentialsValidation(this ILogger logger);

    [LoggerMessage(0x600B, LogLevel.Debug, "{clientId} credentials token request validation success")]
    public static partial void ClientCredentialsValidationSuccess(this ILogger logger, string clientId);

    [LoggerMessage(0x600E, LogLevel.Error, "Error logging {exception}, request details: {@details}")]
    public static partial void TokenRequestLoggingFailed(this ILogger logger, string exception, object details);

    [LoggerMessage(0x6010, LogLevel.Debug, "Start token request validation")]
    public static partial void StartTokenRequestValidation(this ILogger logger);

    [LoggerMessage(0x6011, LogLevel.Trace, "Calling into custom request validator: {type}")]
    public static partial void CallingCustomRequestValidator(this ILogger logger, string type);

    [LoggerMessage(0x6033, LogLevel.Error, "Invalid device code")]
    public static partial void InvalidDeviceCode(this ILogger logger);

    [LoggerMessage(0x6034, LogLevel.Error, "Client {clientId} is trying to use a device code from client {deviceCodeClientId}")]
    public static partial void DeviceCodeClientMismatch(this ILogger logger, string clientId, string deviceCodeClientId);

    [LoggerMessage(0x6035, LogLevel.Error, "Client {clientId} is polling too fast")]
    public static partial void DeviceCodePollingTooFast(this ILogger logger, string clientId);

    [LoggerMessage(0x6036, LogLevel.Error, "Expired device code")]
    public static partial void DeviceCodeExpired(this ILogger logger);

    [LoggerMessage(0x6037, LogLevel.Error, "No scopes authorized for device authorization. Access denied")]
    public static partial void DeviceCodeNoScopesAuthorized(this ILogger logger);

    [LoggerMessage(0x6038, LogLevel.Error, "User has been disabled: {subjectId}")]
    public static partial void DeviceCodeUserDisabled(this ILogger logger, string subjectId);

    [LoggerMessage(0x6060, LogLevel.Debug, "Start resource owner password token request validation")]
    public static partial void StartResourceOwnerPasswordValidation(this ILogger logger);

    [LoggerMessage(0x6061, LogLevel.Debug, "Resource owner password token request validation success.")]
    public static partial void ResourceOwnerPasswordValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6062, LogLevel.Information, "Resource owner password credential type not supported. Configure an IResourceOwnerPasswordValidator.")]
    public static partial void ResourceOwnerPasswordNotSupported(this ILogger logger);

    [LoggerMessage(0x6063, LogLevel.Debug, "Start validation of token exchange request")]
    public static partial void StartTokenExchangeValidation(this ILogger logger);

    [LoggerMessage(0x6064, LogLevel.Debug, "{clientId} token exchange request validation success")]
    public static partial void TokenExchangeValidationSuccess(this ILogger logger, string clientId);

    [LoggerMessage(0x6065, LogLevel.Debug, "Start validation of JWT bearer token request")]
    public static partial void StartJwtBearerValidation(this ILogger logger);

    [LoggerMessage(0x6066, LogLevel.Debug, "{clientId} JWT bearer token request validation success, issuer {issuer}")]
    public static partial void JwtBearerValidationSuccess(this ILogger logger, string clientId, string issuer);

    [LoggerMessage(0x6067, LogLevel.Error, "The keys of trusted issuer {issuer} could not be read")]
    public static partial void TrustedIssuerKeysError(this ILogger logger, Exception exception, string issuer);

    [LoggerMessage(0x6600, LogLevel.Trace, "Creating response for client credentials request")]
    public static partial void CreatingClientCredentialsResponse(this ILogger logger);

    [LoggerMessage(0x6601, LogLevel.Trace, "Creating response for authorization code request")]
    public static partial void CreatingAuthorizationCodeResponse(this ILogger logger);

    [LoggerMessage(0x6602, LogLevel.Trace, "Creating response for refresh token request")]
    public static partial void CreatingRefreshTokenResponse(this ILogger logger);

    [LoggerMessage(0x6603, LogLevel.Trace, "Creating response for device code request")]
    public static partial void CreatingDeviceCodeResponse(this ILogger logger);

    [LoggerMessage(0x6604, LogLevel.Trace, "Creating response for extension grant request")]
    public static partial void CreatingExtensionGrantResponse(this ILogger logger);

    [LoggerMessage(0x66A3, LogLevel.Trace, "Creating response for password request")]
    public static partial void CreatingPasswordResponse(this ILogger logger);

    [LoggerMessage(0x66A4, LogLevel.Trace, "Creating response for token exchange request")]
    public static partial void CreatingTokenExchangeResponse(this ILogger logger);

    [LoggerMessage(EventId = 0x600C, Message = "{Message}, {@details}")]
    public static partial void TokenRequestValidationMessage(this ILogger logger, LogLevel level, string message, object details);

    [LoggerMessage(EventId = 0x600D, Message = "{Message}{@values}, details: {@details}")]
    public static partial void TokenRequestValidationMessageWithValues(this ILogger logger, LogLevel level, string message, object values, object details);

    [LoggerMessage(EventId = 0x600F, Message = "{@details}")]
    public static partial void TokenRequestValidationDetails(this ILogger logger, LogLevel level, object details);
}
