// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Revocation;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x2F47, LogLevel.Trace, "Processing revocation request.")]
    public static partial void ProcessingRevocationRequest(this ILogger logger);

    [LoggerMessage(0x2F49, LogLevel.Warning, "Invalid media type")]
    public static partial void InvalidMediaType(this ILogger logger);

    [LoggerMessage(0x2F50, LogLevel.Debug, "Start revocation request.")]
    public static partial void StartRevocationRequest(this ILogger logger);

    [LoggerMessage(0x2F51, LogLevel.Trace, "Client validation successful")]
    public static partial void ClientValidationSuccessful(this ILogger logger);

    [LoggerMessage(0x2F52, LogLevel.Trace, "Calling into token revocation request validator: {type}")]
    public static partial void CallingIntoTokenRevocationRequestValidator(this ILogger logger, string? type);

    [LoggerMessage(0x2F53, LogLevel.Trace, "Calling into token revocation response generator: {type}")]
    public static partial void CallingIntoTokenRevocationResponseGenerator(this ILogger logger, string? type);

    [LoggerMessage(0x2F54, LogLevel.Information, "Token revocation complete")]
    public static partial void TokenRevocationComplete(this ILogger logger);

    [LoggerMessage(0x2F55, LogLevel.Information, "No matching token found")]
    public static partial void NoMatchingTokenFound(this ILogger logger);

    [LoggerMessage(0x6032, LogLevel.Debug, "ValidateRequestAsync result: {validateRequestResult}")]
    public static partial void RevocationValidationResult(this ILogger logger, TokenRevocationRequestValidationResult validateRequestResult);

    [LoggerMessage(0x602C, LogLevel.Trace, "ValidateRequestAsync called")]
    public static partial void RevocationValidateRequestCalled(this ILogger logger);

    [LoggerMessage(0x602D, LogLevel.Error, "no parameters passed")]
    public static partial void RevocationNoParameters(this ILogger logger);

    [LoggerMessage(0x602E, LogLevel.Error, "no client passed")]
    public static partial void RevocationNoClient(this ILogger logger);

    [LoggerMessage(0x602F, LogLevel.Error, "No token found in request")]
    public static partial void RevocationNoToken(this ILogger logger);

    [LoggerMessage(0x6030, LogLevel.Debug, "Token type hint found in request: {tokenTypeHint}")]
    public static partial void TokenTypeHintFound(this ILogger logger, string tokenTypeHint);

    [LoggerMessage(0x6031, LogLevel.Error, "Invalid token type hint: {tokenTypeHint}")]
    public static partial void InvalidTokenTypeHint(this ILogger logger, string tokenTypeHint);

    [LoggerMessage(0x6608, LogLevel.Trace, "Hint was for access token")]
    public static partial void RevocationHintAccessToken(this ILogger logger);

    [LoggerMessage(0x6609, LogLevel.Trace, "Hint was for refresh token")]
    public static partial void RevocationHintRefreshToken(this ILogger logger);

    [LoggerMessage(0x660A, LogLevel.Trace, "No hint for token type")]
    public static partial void RevocationNoHint(this ILogger logger);

    [LoggerMessage(0x660B, LogLevel.Debug, "Access token revoked")]
    public static partial void AccessTokenRevoked(this ILogger logger);

    [LoggerMessage(0x660C, LogLevel.Warning, "Client {clientId} denied from revoking access token belonging to Client {tokenClientId}")]
    public static partial void AccessTokenRevocationDenied(this ILogger logger, string clientId, string tokenClientId);

    [LoggerMessage(0x660D, LogLevel.Debug, "Refresh token revoked")]
    public static partial void RefreshTokenRevoked(this ILogger logger);

    [LoggerMessage(0x660E, LogLevel.Warning, "Client {clientId} denied from revoking a refresh token belonging to Client {tokenClientId}")]
    public static partial void RefreshTokenRevocationDenied(this ILogger logger, string clientId, string tokenClientId);
}
