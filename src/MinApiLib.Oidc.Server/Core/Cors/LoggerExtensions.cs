// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Cors;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6416, LogLevel.Debug, "AllowAll true, so origin: {origin} is allowed")]
    public static partial void CorsAllowAllOriginAllowed(this ILogger logger, string origin);

    [LoggerMessage(0x6417, LogLevel.Debug, "AllowedOrigins configured and origin {origin} is allowed")]
    public static partial void CorsAllowedOriginsOriginAllowed(this ILogger logger, string origin);

    [LoggerMessage(0x6418, LogLevel.Debug, "AllowedOrigins configured and origin {origin} is not allowed")]
    public static partial void CorsAllowedOriginsOriginNotAllowed(this ILogger logger, string origin);

    [LoggerMessage(0x6419, LogLevel.Debug, "Exiting; origin {origin} is not allowed")]
    public static partial void CorsPolicyServiceOriginNotAllowed(this ILogger logger, string origin);

    [LoggerMessage(0x642D, LogLevel.Debug, "Client list checked and origin: {origin} is allowed")]
    public static partial void ClientListOriginAllowed(this ILogger logger, string origin);

    [LoggerMessage(0x642E, LogLevel.Debug, "Client list checked and origin: {origin} is not allowed")]
    public static partial void ClientListOriginNotAllowed(this ILogger logger, string origin);

    [LoggerMessage(0x6616, LogLevel.Debug, "CORS request made for path: {path} from origin: {origin}")]
    public static partial void CorsRequest(this ILogger logger, PathString path, string origin);

    [LoggerMessage(0x6617, LogLevel.Debug, "CorsPolicyService allowed origin: {origin}")]
    public static partial void CorsOriginAllowed(this ILogger logger, string origin);

    [LoggerMessage(0x6618, LogLevel.Warning, "CorsPolicyService did not allow origin: {origin}")]
    public static partial void CorsOriginNotAllowed(this ILogger logger, string origin);

    [LoggerMessage(0x6619, LogLevel.Debug, "CORS request made for path: {path} from origin: {origin} but was ignored because path was not for an allowed OidcServer CORS endpoint")]
    public static partial void CorsRequestIgnored(this ILogger logger, PathString path, string origin);
}
