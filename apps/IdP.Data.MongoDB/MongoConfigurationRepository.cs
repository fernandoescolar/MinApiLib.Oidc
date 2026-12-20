// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal class MongoConfigurationRepository<T>(IMongoCollection<T> collection, Func<T, string> id) : IConfigurationRepository<T>
    where T : class
{
    protected IMongoCollection<T> Collection { get; } = collection;

    public Task<T?> FindAsync(string id, CancellationToken cancellationToken) => Collection.Find(ById(id)).FirstOrDefaultAsync(cancellationToken)!;

    public Task<List<T>> ListAsync(CancellationToken cancellationToken)
        => Collection.Find(FilterDefinition<T>.Empty).Sort(Builders<T>.Sort.Ascending("_id")).ToListAsync(cancellationToken);

    public async Task<bool> SaveAsync(T item, CancellationToken cancellationToken)
    {
        var result = await Collection.ReplaceOneAsync(ById(id(item)), item, new ReplaceOptions { IsUpsert = true }, cancellationToken);
        return result.MatchedCount == 0;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
        => (await Collection.DeleteOneAsync(ById(id), cancellationToken)).DeletedCount > 0;

    private static FilterDefinition<T> ById(string id) => Builders<T>.Filter.Eq("_id", id);
}
