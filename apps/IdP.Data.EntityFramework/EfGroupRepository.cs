// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal sealed class EfGroupRepository(IDbContextFactory<IdPDbContext> contexts) : EfRepository<IdPGroup>(contexts), IGroupRepository
{
    public Task RenameRoleAsync(string role, string? newName, CancellationToken cancellationToken)
        => ChangeAsync(g => g.Roles.Contains(role), group => group.Roles = RoleNames.Rename(group.Roles, role, newName), cancellationToken);
}
