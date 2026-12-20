// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// The collections of the users and the roles, shared by the stores. Resolve it to query them directly.
/// </summary>
/// <typeparam name="TUser">The user type.</typeparam>
/// <typeparam name="TRole">The role type.</typeparam>
public sealed class MongoIdentityCollections<TUser, TRole>
    where TUser : OidcIdentityUser
    where TRole : OidcIdentityRole
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MongoIdentityCollections{TUser, TRole}"/> class.
    /// </summary>
    public MongoIdentityCollections(IMongoDatabase database, MongoIdentityOptions options)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(options);
        MongoIdentityClassMaps.Register();
        Users = database.GetCollection<TUser>(options.UsersCollection);
        Roles = database.GetCollection<TRole>(options.RolesCollection);
    }

    /// <summary>
    /// The users.
    /// </summary>
    public IMongoCollection<TUser> Users { get; }

    /// <summary>
    /// The roles.
    /// </summary>
    public IMongoCollection<TRole> Roles { get; }

    /// <summary>
    /// Creates the indexes the stores query by: unique user names, unique e-mail addresses (when there is one),
    /// external logins, passkey credentials, role names in the users, and unique role names.
    /// </summary>
    public async Task CreateIndexesAsync(CancellationToken cancellationToken = default)
    {
        var users = Builders<TUser>.IndexKeys;
        await Users.Indexes.CreateManyAsync(
        [
            new CreateIndexModel<TUser>(users.Ascending(u => u.NormalizedUserName), new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<TUser>(users.Ascending(u => u.NormalizedEmail), new CreateIndexOptions<TUser>
            {
                Unique = true,
                PartialFilterExpression = Builders<TUser>.Filter.Type(u => u.NormalizedEmail, BsonType.String)
            }),
            new CreateIndexModel<TUser>(users.Ascending("Logins.LoginProvider").Ascending("Logins.ProviderKey")),
            new CreateIndexModel<TUser>(users.Ascending("Passkeys.CredentialId")),
            new CreateIndexModel<TUser>(users.Ascending(u => u.Roles))
        ], cancellationToken).ConfigureAwait(false);

        await Roles.Indexes.CreateOneAsync(
            new CreateIndexModel<TRole>(Builders<TRole>.IndexKeys.Ascending(r => r.NormalizedName), new CreateIndexOptions { Unique = true }),
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}
