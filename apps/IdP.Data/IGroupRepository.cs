// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

public interface IGroupRepository : IRepository<IdPGroup>
{
    /// <summary>Changes the name of a role in the groups that have it, or takes it away when the new name is null.</summary>
    Task RenameRoleAsync(string role, string? newName, CancellationToken cancellationToken);
}
