// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Introspection;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x2F30, LogLevel.Trace, "Processing introspection request.", EventName = "ProcessingIntrospectionRequest")]
    public static partial void ProcessingIntrospectionRequest(this ILogger logger);

    [LoggerMessage(0x2F32, LogLevel.Warning, "Invalid media type for introspection endpoint")]
    public static partial void InvalidMediaTypeForIntrospectionEndpoint(this ILogger logger);

    [LoggerMessage(0x2F33, LogLevel.Debug, "Starting introspection request.")]
    public static partial void StartingIntrospectionRequest(this ILogger logger);

    [LoggerMessage(0x2F34, LogLevel.Error, "API unauthorized to call introspection endpoint. aborting.")]
    public static partial void APIUnauthorizedToCallIntrospectionEndpoint(this ILogger logger);

    [LoggerMessage(0x2F36, LogLevel.Trace, "Calling into introspection request validator: {type}")]
    public static partial void CallingIntoIntrospectionRequestValidator(this ILogger logger, string? type);

    [LoggerMessage(0x2F37, LogLevel.Trace, "Calling into introspection response generator: {type}")]
    public static partial void CallingIntoIntrospectionResponseGenerator(this ILogger logger, string? type);

    [LoggerMessage(0x2F38, LogLevel.Information, "Success token introspection. Token active: {tokenActive}, for API name: {apiName}")]
    public static partial void SuccessTokenIntrospection(this ILogger logger, bool tokenActive, string apiName);

    [LoggerMessage(0x2F39, LogLevel.Error, "Failed token introspection: {error}, for API name: {apiName}")]
    public static partial void FailedTokenIntrospection(this ILogger logger, string error, string apiName);

    [LoggerMessage(0x604C, LogLevel.Debug, "Introspection request validation started.")]
    public static partial void IntrospectionValidationStarted(this ILogger logger);

    [LoggerMessage(0x604D, LogLevel.Error, "Token is missing")]
    public static partial void IntrospectionTokenMissing(this ILogger logger);

    [LoggerMessage(0x604E, LogLevel.Debug, "Token is invalid.")]
    public static partial void IntrospectionTokenInvalid(this ILogger logger);

    [LoggerMessage(0x604F, LogLevel.Debug, "Introspection request validation successful.")]
    public static partial void IntrospectionValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6648, LogLevel.Trace, "Creating introspection response")]
    public static partial void CreatingIntrospectionResponse(this ILogger logger);

    [LoggerMessage(0x6649, LogLevel.Debug, "Creating introspection response for inactive token.")]
    public static partial void CreatingInactiveIntrospectionResponse(this ILogger logger);

    [LoggerMessage(0x664A, LogLevel.Debug, "Creating introspection response for active token.")]
    public static partial void CreatingActiveIntrospectionResponse(this ILogger logger);

    [LoggerMessage(0x664B, LogLevel.Error, "Expected scope {scopes} is missing in token")]
    public static partial void ExpectedScopeMissing(this ILogger logger, IEnumerable<string> scopes);
}
