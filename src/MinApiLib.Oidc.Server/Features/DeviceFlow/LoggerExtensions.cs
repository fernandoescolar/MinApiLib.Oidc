// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.DeviceFlow;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x2F00, LogLevel.Trace, "Processing device authorize request.")]
    public static partial void ProcessingDeviceAuthorizeRequest(this ILogger logger);

    [LoggerMessage(0x2F01, LogLevel.Warning, "Invalid content type for device authorize endpoint")]
    public static partial void InvalidHttpRequestForDeviceAuthorizeEndpoint(this ILogger logger);

    [LoggerMessage(0x2F02, LogLevel.Debug, "Start device authorize request.")]
    public static partial void StartDeviceAuthorizeRequest(this ILogger logger);

    [LoggerMessage(0x2F03, LogLevel.Trace, "Calling into device authorize response generator: {type}")]
    public static partial void CallingIntoDeviceAuthorizeResponseGenerator(this ILogger logger, string? type);

    [LoggerMessage(0x2F04, LogLevel.Debug, "Device authorize request success.")]
    public static partial void DeviceAuthorizeRequestSuccess(this ILogger logger);

    [LoggerMessage(0x2F05, LogLevel.Error, "Device authorization error: {error}:{errorDescriptions}")]
    public static partial void DeviceAuthorizationError(this ILogger logger, string error, string errorDescriptions);

    [LoggerMessage(0x6039, LogLevel.Debug, "Start device authorization request validation")]
    public static partial void StartDeviceAuthorizationValidation(this ILogger logger);

    [LoggerMessage(0x603A, LogLevel.Debug, "{clientId} device authorization request validation success")]
    public static partial void DeviceAuthorizationValidationSuccess(this ILogger logger, string clientId);

    [LoggerMessage(0x603B, LogLevel.Error, "{message}\n{requestDetails}")]
    public static partial void DeviceAuthorizationRequestError(this ILogger logger, string message, object requestDetails);

    [LoggerMessage(0x603C, LogLevel.Error, "{message}: {detail}\n{requestDetails}")]
    public static partial void DeviceAuthorizationRequestErrorWithDetail(this ILogger logger, string message, string detail, object requestDetails);

    [LoggerMessage(0x660F, LogLevel.Trace, "Creating response for device authorization request")]
    public static partial void CreatingDeviceAuthorizationResponse(this ILogger logger);
}
