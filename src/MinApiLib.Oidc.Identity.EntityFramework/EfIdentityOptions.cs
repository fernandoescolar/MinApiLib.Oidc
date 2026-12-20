// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.EntityFramework;

/// <summary>
/// Options of the Identity stores on Entity Framework Core.
/// </summary>
public sealed class EfIdentityOptions
{
    /// <summary>
    /// The Data Protection purpose the authenticator keys are protected with. Changing it makes the stored keys unreadable.
    /// </summary>
    public string AuthenticatorKeyProtectionPurpose { get; set; } = "MinApiLib.Oidc.Identity.EntityFramework.AuthenticatorKey";
}
