// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

public static class IdPDatabaseExtensions
{
    /// <summary>The groups the user belongs to, in order of name.</summary>
    public static async Task<List<IdPGroup>> GroupsOfAsync(this IIdPDatabase database, IdPUser user, CancellationToken cancellationToken)
    {
        var ids = user.Groups;
        return ids.Count == 0 ? [] : await database.Groups.ListAsync(groups => groups.Where(g => ids.Contains(g.Id)).OrderBy(g => g.Name), cancellationToken);
    }
}
