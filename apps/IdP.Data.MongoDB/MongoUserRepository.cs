// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal sealed class MongoUserRepository(IMongoCollection<IdPUser> users) : MongoRepository<IdPUser>(users), IUserRepository
{
    private static readonly FilterDefinitionBuilder<IdPUser> F = Builders<IdPUser>.Filter;
    private static readonly UpdateDefinitionBuilder<IdPUser> U = Builders<IdPUser>.Update;

    public Task<PagedResult<IdPUser>> SearchAsync(UserSearch search, int skip, int take, CancellationToken cancellationToken)
    {
        var filters = new List<FilterDefinition<IdPUser>> { F.Empty };
        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var text = MongoText.Containing(search.Text);
            filters.Add(F.Or(F.Regex(u => u.UserName, text), F.Regex(u => u.Email, text), F.Regex(u => u.FirstName, text), F.Regex(u => u.LastName, text)));
        }

        if (!string.IsNullOrWhiteSpace(search.Role))
        {
            filters.Add(F.AnyEq(u => u.Roles, search.Role));
        }

        if (!string.IsNullOrWhiteSpace(search.Group))
        {
            filters.Add(F.AnyEq(u => u.Groups, search.Group));
        }

        if (search.Enabled is { } enabled)
        {
            filters.Add(F.Eq(u => u.Enabled, enabled));
        }

        return Collection.PageAsync(F.And(filters), Builders<IdPUser>.Sort.Ascending(u => u.NormalizedUserName), skip, take, cancellationToken);
    }

    public async Task<long> AddToGroupAsync(string groupId, IReadOnlyCollection<string> userIds, CancellationToken cancellationToken)
    {
        var result = await Collection.UpdateManyAsync(F.In(u => u.Id, userIds), U.AddToSet(u => u.Groups, groupId).Set(u => u.UpdatedAt, DateTime.UtcNow), cancellationToken: cancellationToken);
        return result.MatchedCount;
    }

    public Task RemoveFromGroupAsync(string groupId, IReadOnlyCollection<string>? userIds, CancellationToken cancellationToken)
    {
        var members = F.AnyEq(u => u.Groups, groupId);
        return Collection.UpdateManyAsync(
            userIds == null ? members : F.And(members, F.In(u => u.Id, userIds)),
            U.Pull(u => u.Groups, groupId).Set(u => u.UpdatedAt, DateTime.UtcNow),
            cancellationToken: cancellationToken);
    }

    public Task RenameRoleAsync(string role, string? newName, CancellationToken cancellationToken)
        => Collection.UpdateManyAsync(F.AnyEq(u => u.Roles, role), newName == null ? U.Pull(u => u.Roles, role) : U.Set("Roles.$", newName), cancellationToken: cancellationToken);

    public Task SetLastSignInAsync(string userId, DateTime when, CancellationToken cancellationToken)
        => Collection.UpdateOneAsync(u => u.Id == userId, U.Set(u => u.LastSignInAt, when), cancellationToken: cancellationToken);
}
