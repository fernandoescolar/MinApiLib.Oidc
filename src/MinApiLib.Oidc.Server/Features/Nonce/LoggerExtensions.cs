// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Nonce;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x2F62, LogLevel.Trace, "Processing nonce request.")]
    public static partial void ProcessingNonceRequest(this ILogger logger);

    [LoggerMessage(0x2F63, LogLevel.Warning, "Invalid content type for nonce endpoint")]
    public static partial void InvalidHttpRequestForNonceEndpoint(this ILogger logger);

    [LoggerMessage(0x2F64, LogLevel.Debug, "Start nonce request.")]
    public static partial void StartNonceRequest(this ILogger logger);

    [LoggerMessage(0x2F65, LogLevel.Trace, "Calling into nonce request validator: {type}")]
    public static partial void CallingIntoNonceRequestValidator(this ILogger logger, string? type);

    [LoggerMessage(0x2F66, LogLevel.Trace, "Calling into nonce request response generator: {type}")]
    public static partial void CallingIntoNonceRequestResponseGenerator(this ILogger logger, string? type);

    [LoggerMessage(0x2F67, LogLevel.Debug, "Nonce request success.")]
    public static partial void NonceRequestSuccess(this ILogger logger);

    [LoggerMessage(0x10010, LogLevel.Error, "Invalid token parameter")]
    public static partial void MissingTokenParameter(this ILogger logger);

    [LoggerMessage(0x10011, LogLevel.Error, "Invalid token parameter")]
    public static partial void InvalidTokenParameter(this ILogger logger);

    [LoggerMessage(0x10012, LogLevel.Error, "Invalid client")]
    public static partial void InvalidClient(this ILogger logger);

    [LoggerMessage(0x10013, LogLevel.Error, "Token contains no sub claim")]
    public static partial void TokenContainsNoSubClaim(this ILogger logger);

    [LoggerMessage(0x10014, LogLevel.Error, "User is not active: {sub}")]
    public static partial void UserIsNotActive(this ILogger logger, string sub);

    [LoggerMessage(0x1001F, LogLevel.Debug, "Creating Nonce endpoint response.")]
    public static partial void CreatingNonceEndpointResponse(this ILogger<NonceResponseGenerator> logger);
}
