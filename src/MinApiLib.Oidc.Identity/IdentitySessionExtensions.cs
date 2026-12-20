// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// Session helpers for the request.
/// </summary>
public static class IdentitySessionExtensions
{
    /// <summary>
    /// Re-issues the session cookie with the user's current security stamp, after the user changed a credential.
    /// See <see cref="IdentitySessionValidator{TUser}.RefreshAsync"/>.
    /// </summary>
    public static Task RefreshIdentitySessionAsync<TUser>(this HttpContext http)
        where TUser : class
    {
        ArgumentNullException.ThrowIfNull(http);
        return http.RequestServices.GetRequiredService<IdentitySessionValidator<TUser>>().RefreshAsync(http);
    }

    /// <summary>
    /// Tells <see cref="RefreshIdentitySessionAsync{TUser}"/> not to renew the session in this request, because the
    /// request ends it on purpose.
    /// </summary>
    public static void SkipIdentitySessionRefresh(this HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);
        http.Items[OidcIdentityConstants.SkipSessionRefreshItem] = true;
    }
}
