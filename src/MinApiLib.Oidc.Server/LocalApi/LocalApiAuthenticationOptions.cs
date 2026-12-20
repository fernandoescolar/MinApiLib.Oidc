// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.LocalApi;

/// <summary>
/// Options for local API authentication
/// </summary>
/// <seealso cref="Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions" />
public class LocalApiAuthenticationOptions : AuthenticationSchemeOptions
{
    /// <summary>
    /// Allows setting a specific required scope (optional)
    /// </summary>
    public string? ExpectedScope { get; set; }

    /// <summary>
    /// Specifies whether the token should be saved in the authentication properties
    /// </summary>
    public bool SaveToken { get; set; } = true;

    /// <summary>
    /// Allows implementing events
    /// </summary>
    public new LocalApiAuthenticationEvents? Events
    {
        get { return (LocalApiAuthenticationEvents?)base.Events; }
        set { base.Events = value; }
    }
}
