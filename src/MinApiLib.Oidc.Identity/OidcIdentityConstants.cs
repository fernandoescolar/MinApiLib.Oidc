// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// Names used by the ASP.NET Core Identity integration.
/// </summary>
public static class OidcIdentityConstants
{
    /// <summary>
    /// The session claim that holds the user's security stamp when the session started.
    /// </summary>
    public const string SecurityStampClaimType = "security_stamp";

    /// <summary>
    /// The <see cref="HttpContext.Items"/> key that tells <see cref="IdentitySessionValidator{TUser}.RefreshAsync"/>
    /// not to renew the session, because the request ends it on purpose.
    /// </summary>
    public const string SkipSessionRefreshItem = "MinApiLib.Oidc.Identity.SkipSessionRefresh";
}
