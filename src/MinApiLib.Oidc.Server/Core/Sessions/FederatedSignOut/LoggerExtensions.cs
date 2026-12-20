// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Sessions.FederatedSignOut;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x664C, LogLevel.Debug, "Processing federated signout")]
    public static partial void ProcessingFederatedSignOut(this ILogger logger);

    [LoggerMessage(0x664D, LogLevel.Debug, "Rendering signout callback iframe")]
    public static partial void RenderingSignOutCallbackIframe(this ILogger logger);

    [LoggerMessage(0x664E, LogLevel.Debug, "No signout callback iframe to render")]
    public static partial void NoSignOutCallbackIframe(this ILogger logger);
}
