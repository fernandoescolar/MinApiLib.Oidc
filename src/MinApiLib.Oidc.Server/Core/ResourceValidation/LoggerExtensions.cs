// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.ResourceValidation;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x603D, LogLevel.Error, "Invalid parsed scope {scope}, message: {error}")]
    public static partial void InvalidParsedScope(this ILogger logger, string scope, string error);

    [LoggerMessage(0x603E, LogLevel.Error, "Resource indicator {resourceIndicator} does not match an API resource of the requested scopes.")]
    public static partial void ResourceIndicatorNotMatched(this ILogger logger, string resourceIndicator);

    [LoggerMessage(0x603F, LogLevel.Error, "Scope {scope} not found in store.")]
    public static partial void ScopeNotFound(this ILogger logger, string scope);

    [LoggerMessage(0x6040, LogLevel.Error, "Client {client} is not allowed access to scope {scope}.")]
    public static partial void ClientNotAllowedScope(this ILogger logger, string client, string scope);

    [LoggerMessage(0x6041, LogLevel.Error, "Client {client} is not allowed access to scope offline_access (via AllowOfflineAccess setting).")]
    public static partial void ClientNotAllowedOfflineAccess(this ILogger logger, string client);

    [LoggerMessage(0x605F, LogLevel.Debug, "Scope parsing ignoring scope {scope}")]
    public static partial void ScopeParsingIgnored(this ILogger logger, string scope);
}
