// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Infrastructure;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6244, LogLevel.Trace, "Cache miss for {cacheKey}")]
    public static partial void CacheMiss(this ILogger logger, string cacheKey);

    [LoggerMessage(0x6245, LogLevel.Trace, "Setting item in cache for {cacheKey}")]
    public static partial void CacheSet(this ILogger logger, string cacheKey);

    [LoggerMessage(0x6246, LogLevel.Trace, "Cache hit for {cacheKey}")]
    public static partial void CacheHit(this ILogger logger, string cacheKey);
}
