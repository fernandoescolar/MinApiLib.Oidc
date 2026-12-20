// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.LocalApi;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x664F, LogLevel.Trace, "HandleAuthenticateAsync called")]
    public static partial void HandleAuthenticateCalled(this ILogger logger);

    [LoggerMessage(0x6650, LogLevel.Trace, "Token found: {token}")]
    public static partial void TokenFound(this ILogger logger, string token);

    [LoggerMessage(0x6651, LogLevel.Trace, "Failed to validate the token")]
    public static partial void TokenValidationFailed(this ILogger logger);

    [LoggerMessage(0x6652, LogLevel.Information, "Local API request rejected: {reason}")]
    public static partial void LocalApiRequestRejected(this ILogger logger, string reason);

    [LoggerMessage(0x6653, LogLevel.Trace, "Successfully validated the token.")]
    public static partial void TokenValidated(this ILogger logger);
}
