// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Validation;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6058, LogLevel.Error, "No validator found for grant type")]
    public static partial void NoExtensionGrantValidator(this ILogger logger);

    [LoggerMessage(0x6059, LogLevel.Trace, "Calling into custom grant validator: {type}")]
    public static partial void CallingCustomGrantValidator(this ILogger logger, string type);

    [LoggerMessage(0x605A, LogLevel.Error, "Grant validation error: {message}")]
    public static partial void GrantValidationError(this ILogger logger, Exception exception, string message);

    [LoggerMessage(0x605D, LogLevel.Debug, "{requestedUri} is not a valid loopback redirect URI")]
    public static partial void InvalidLoopbackRedirectUri(this ILogger logger, string requestedUri);

    [LoggerMessage(0x605E, LogLevel.Debug, "{requestedUri} does not match a registered loopback redirect URI")]
    public static partial void UnregisteredLoopbackRedirectUri(this ILogger logger, string requestedUri);
}
