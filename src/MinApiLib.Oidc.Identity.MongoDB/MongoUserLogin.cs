// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// An external login of a user (Google, Entra ID, another OpenID Connect provider), kept in the user document.
/// </summary>
[BsonIgnoreExtraElements(Inherited = true)]
public class MongoUserLogin
{
    /// <summary>
    /// The authentication scheme of the provider.
    /// </summary>
    public string LoginProvider { get; set; } = default!;

    /// <summary>
    /// The user's id at the provider.
    /// </summary>
    public string ProviderKey { get; set; } = default!;

    /// <summary>
    /// The provider's name, to show to the user.
    /// </summary>
    public string? ProviderDisplayName { get; set; }

    /// <summary>
    /// When the login was linked to the user.
    /// </summary>
    public DateTime LinkedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Creates the <see cref="UserLoginInfo"/>.
    /// </summary>
    public UserLoginInfo ToInfo() => new(LoginProvider, ProviderKey, ProviderDisplayName);
}
