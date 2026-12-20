// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.DPoP;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6050, LogLevel.Debug, "DPoP proof rejected: {description}")]
    public static partial void DPoPProofException(this ILogger logger, string description, Exception exception);

    [LoggerMessage(0x6053, LogLevel.Information, "DPoP proof validation failed: {description}")]
    public static partial void DPoPValidationFailed(this ILogger logger, string description);
}
