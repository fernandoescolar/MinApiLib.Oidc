// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// Options of the ASP.NET Core Identity integration.
/// </summary>
public sealed class OidcIdentityOptions
{
    /// <summary>
    /// Whether the server's session cookie is checked against the user: it is rejected when the user no longer
    /// exists, is not active or has a new security stamp. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ValidateSessionCookie { get; set; } = true;

    /// <summary>
    /// How often the session cookie is checked. Defaults to zero, every request: disabling a user or changing the
    /// password ends the user's sessions at once, at the cost of reading the user on each request.
    /// </summary>
    public TimeSpan SecurityStampValidationInterval { get; set; } = TimeSpan.Zero;
}
