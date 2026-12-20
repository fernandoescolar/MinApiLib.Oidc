// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>
/// The users, for queries and for changes to many of them. One user is created and changed with the
/// <see cref="UserManager{TUser}"/>, which validates and normalizes it.
/// </summary>
public interface IUserRepository : IReadRepository<IdPUser>
{
    /// <summary>The users in order of user name.</summary>
    Task<PagedResult<IdPUser>> SearchAsync(UserSearch search, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Adds the users to the group; answers how many of them exist.</summary>
    Task<long> AddToGroupAsync(string groupId, IReadOnlyCollection<string> userIds, CancellationToken cancellationToken);

    /// <summary>Takes the users, or every user when they are null, out of the group.</summary>
    Task RemoveFromGroupAsync(string groupId, IReadOnlyCollection<string>? userIds, CancellationToken cancellationToken);

    /// <summary>Changes the name of a role in the users that have it, or takes it away when the new name is null.</summary>
    Task RenameRoleAsync(string role, string? newName, CancellationToken cancellationToken);

    Task SetLastSignInAsync(string userId, DateTime when, CancellationToken cancellationToken);
}
