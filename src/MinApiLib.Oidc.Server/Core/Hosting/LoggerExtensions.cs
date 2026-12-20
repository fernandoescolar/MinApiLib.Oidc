// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Hosting;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x624E, LogLevel.Warning, "Endpoint disabled: {endpoint}")]
    public static partial void EndpointDisabled(this ILogger logger, string endpoint);

    [LoggerMessage(0x661F, LogLevel.Information, "Invoking OidcServer endpoint: {endpointType} for {url}")]
    public static partial void InvokingEndpoint(this ILogger logger, string endpointType, string url);

    [LoggerMessage(0x6620, LogLevel.Trace, "Invoking result: {type}")]
    public static partial void InvokingResult(this ILogger logger, string type);

    [LoggerMessage(0x6621, LogLevel.Critical, "Unhandled exception: {message}")]
    public static partial void UnhandledException(this ILogger logger, Exception exception, string message);

    [LoggerMessage(0x6623, LogLevel.Debug, "MTLS authentication failed, error: {error}.")]
    public static partial void MtlsAuthenticationFailed(this ILogger logger, string? error);
}
