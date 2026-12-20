// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal sealed class EfUserRepository(IDbContextFactory<IdPDbContext> contexts) : EfRepository<IdPUser>(contexts), IUserRepository
{
    public async Task<PagedResult<IdPUser>> SearchAsync(UserSearch search, int skip, int take, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        var users = Query(context);
        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var text = search.Text.Trim().ToUpperInvariant();
            users = users.Where(u => u.NormalizedUserName.Contains(text) || u.Email!.ToUpper().Contains(text) || u.FirstName!.ToUpper().Contains(text) || u.LastName!.ToUpper().Contains(text));
        }

        if (!string.IsNullOrWhiteSpace(search.Role))
        {
            users = users.Where(u => u.Roles.Contains(search.Role));
        }

        if (!string.IsNullOrWhiteSpace(search.Group))
        {
            users = users.Where(u => u.Groups.Contains(search.Group));
        }

        if (search.Enabled is { } enabled)
        {
            users = users.Where(u => u.Enabled == enabled);
        }

        return await users.OrderBy(u => u.NormalizedUserName).PageAsync(skip, take, cancellationToken);
    }

    public Task<long> AddToGroupAsync(string groupId, IReadOnlyCollection<string> userIds, CancellationToken cancellationToken)
        => ChangeAsync(u => userIds.Contains(u.Id), user =>
        {
            if (!user.Groups.Contains(groupId))
            {
                user.Groups = [.. user.Groups, groupId];
                user.UpdatedAt = DateTime.UtcNow;
            }
        }, cancellationToken);

    public Task RemoveFromGroupAsync(string groupId, IReadOnlyCollection<string>? userIds, CancellationToken cancellationToken)
    {
        void Remove(IdPUser user)
        {
            user.Groups = [.. user.Groups.Where(g => g != groupId)];
            user.UpdatedAt = DateTime.UtcNow;
        }

        return userIds == null
            ? ChangeAsync(u => u.Groups.Contains(groupId), Remove, cancellationToken)
            : ChangeAsync(u => u.Groups.Contains(groupId) && userIds.Contains(u.Id), Remove, cancellationToken);
    }

    public Task RenameRoleAsync(string role, string? newName, CancellationToken cancellationToken)
        => ChangeAsync(u => u.Roles.Contains(role), user => user.Roles = RoleNames.Rename(user.Roles, role, newName), cancellationToken);

    public async Task SetLastSignInAsync(string userId, DateTime when, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        await context.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(user => user.SetProperty(u => u.LastSignInAt, when), cancellationToken);
    }
}
