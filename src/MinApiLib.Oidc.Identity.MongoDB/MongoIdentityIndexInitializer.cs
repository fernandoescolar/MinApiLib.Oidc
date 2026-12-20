// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// Creates the indexes of the Identity stores when the host starts.
/// </summary>
internal sealed partial class MongoIdentityIndexInitializer<TUser, TRole>(
    MongoIdentityCollections<TUser, TRole> collections,
    ILogger<MongoIdentityIndexInitializer<TUser, TRole>> logger) : IHostedService
    where TUser : MongoIdentityUser
    where TRole : MongoIdentityRole
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await collections.CreateIndexesAsync(cancellationToken).ConfigureAwait(false);
        IndexesCreated(logger, collections.Users.CollectionNamespace.CollectionName, collections.Roles.CollectionNamespace.CollectionName);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(0x7100, LogLevel.Debug, "Created the Identity indexes on the MongoDB collections {users} and {roles}")]
    private static partial void IndexesCreated(ILogger logger, string users, string roles);
}
