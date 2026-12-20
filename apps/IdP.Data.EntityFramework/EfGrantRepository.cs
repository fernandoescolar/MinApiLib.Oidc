// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal sealed class EfGrantRepository(IDbContextFactory<IdPDbContext> contexts) : IGrantRepository
{
    public async Task<PagedResult<PersistedGrant>> SearchAsync(GrantSearch search, int skip, int take, CancellationToken cancellationToken)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var grants = context.Set<PersistedGrantEntity>().AsNoTracking();
        if (!string.IsNullOrEmpty(search.SubjectId))
        {
            grants = grants.Where(g => g.SubjectId == search.SubjectId);
        }

        if (!string.IsNullOrEmpty(search.ClientId))
        {
            grants = grants.Where(g => g.ClientId == search.ClientId);
        }

        if (!string.IsNullOrEmpty(search.Type))
        {
            grants = grants.Where(g => g.Type == search.Type);
        }

        if (!string.IsNullOrEmpty(search.SessionId))
        {
            grants = grants.Where(g => g.SessionId == search.SessionId);
        }

        var page = await grants.OrderByDescending(g => g.CreationTime).ThenBy(g => g.Id).PageAsync(skip, take, cancellationToken);
        return new PagedResult<PersistedGrant>(page.Items.Select(g => g.ToModel()).ToList(), page.Total);
    }

    public async Task<long> CountActiveAsync(string? type, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<PersistedGrantEntity>().LongCountAsync(g => (type == null || g.Type == type) && (g.Expiration == null || g.Expiration > now), cancellationToken);
    }
}
