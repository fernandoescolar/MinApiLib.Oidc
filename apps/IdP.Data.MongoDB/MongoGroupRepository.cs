// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal sealed class MongoGroupRepository(IMongoCollection<IdPGroup> groups) : MongoRepository<IdPGroup>(groups), IGroupRepository
{
    private static readonly UpdateDefinitionBuilder<IdPGroup> U = Builders<IdPGroup>.Update;

    public Task RenameRoleAsync(string role, string? newName, CancellationToken cancellationToken)
        => Collection.UpdateManyAsync(
            Builders<IdPGroup>.Filter.AnyEq(g => g.Roles, role), newName == null ? U.Pull(g => g.Roles, role) : U.Set("Roles.$", newName), cancellationToken: cancellationToken);
}
