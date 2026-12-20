// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal sealed class MongoGrantRepository(IMongoCollection<PersistedGrantDocument> grants) : IGrantRepository
{
    private static readonly FilterDefinitionBuilder<PersistedGrantDocument> F = Builders<PersistedGrantDocument>.Filter;

    public async Task<PagedResult<PersistedGrant>> SearchAsync(GrantSearch search, int skip, int take, CancellationToken cancellationToken)
    {
        var filters = new List<FilterDefinition<PersistedGrantDocument>> { F.Empty };
        AddEqual(filters, g => g.SubjectId, search.SubjectId);
        AddEqual(filters, g => g.ClientId, search.ClientId);
        AddEqual(filters, g => g.Type, search.Type);
        AddEqual(filters, g => g.SessionId, search.SessionId);
        var page = await grants.PageAsync(F.And(filters), Builders<PersistedGrantDocument>.Sort.Descending(g => g.CreationTime), skip, take, cancellationToken);
        return new PagedResult<PersistedGrant>(page.Items.Select(g => g.ToModel()).ToList(), page.Total);
    }

    public Task<long> CountActiveAsync(string? type, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return grants.CountDocumentsAsync(g => (type == null || g.Type == type) && (g.Expiration == null || g.Expiration > now), cancellationToken: cancellationToken);
    }

    private static void AddEqual(List<FilterDefinition<PersistedGrantDocument>> filters, Expression<Func<PersistedGrantDocument, string?>> field, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            filters.Add(F.Eq(field, value));
        }
    }
}
