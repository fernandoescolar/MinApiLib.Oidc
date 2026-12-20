// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// Options of the MongoDB stores of ASP.NET Core Identity.
/// </summary>
public sealed class MongoIdentityOptions
{
    /// <summary>
    /// The connection string. Leave it empty to use an <see cref="IMongoClient"/> registered by the host.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// The database name. Defaults to <c>identity</c>.
    /// </summary>
    public string DatabaseName { get; set; } = "identity";

    /// <summary>
    /// The collection of the users. Defaults to <c>users</c>.
    /// </summary>
    public string UsersCollection { get; set; } = "users";

    /// <summary>
    /// The collection of the roles. Defaults to <c>roles</c>.
    /// </summary>
    public string RolesCollection { get; set; } = "roles";

    /// <summary>
    /// The Data Protection purpose that protects the TOTP secrets. Changing it makes the stored secrets unreadable,
    /// and those users have to set up their authenticator again.
    /// </summary>
    public string AuthenticatorKeyProtectionPurpose { get; set; } = "MinApiLib.Oidc.Identity.MongoDB.AuthenticatorKey";

    /// <summary>
    /// Whether to create the indexes when the host starts. Defaults to <see langword="true"/>.
    /// </summary>
    public bool CreateIndexes { get; set; } = true;
}
