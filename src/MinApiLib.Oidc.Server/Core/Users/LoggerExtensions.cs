// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Users;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6247, LogLevel.Debug, "Get profile called for subject {subject} from client {client} with claim types {claimTypes} via {caller}")]
    public static partial void ProfileRequested(this ILogger logger, string subject, string client, IEnumerable<string> claimTypes, string caller);

    [LoggerMessage(0x6248, LogLevel.Debug, "Issued claims: {claims}")]
    public static partial void IssuedClaims(this ILogger logger, IEnumerable<string> claims);

    [LoggerMessage(0x6415, LogLevel.Debug, "IsActive called from: {caller}")]
    public static partial void IsActiveCalled(this ILogger logger, string caller);
}
