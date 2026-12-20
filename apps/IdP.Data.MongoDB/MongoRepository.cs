// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal class MongoRepository<T>(IMongoCollection<T> collection) : IRepository<T>
    where T : class
{
    protected IMongoCollection<T> Collection { get; } = collection;

    public Task<T?> FindAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken)
        => Collection.Find(filter).FirstOrDefaultAsync(cancellationToken)!;

    public Task<bool> AnyAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken)
        => Collection.Find(filter).AnyAsync(cancellationToken);

    public Task<long> CountAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken)
        => Collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);

    public Task<List<TResult>> ListAsync<TResult>(Func<IQueryable<T>, IQueryable<TResult>> query, CancellationToken cancellationToken)
        => query(Collection.AsQueryable()).ToListAsync(cancellationToken);

    public async Task InsertAsync(T item, CancellationToken cancellationToken)
    {
        try
        {
            await Collection.InsertOneAsync(item, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.IsDuplicateKey())
        {
            throw new DuplicateKeyException(ex.Message, ex);
        }
    }

    public async Task ReplaceAsync(T item, CancellationToken cancellationToken)
    {
        // The ids of the items that are replaced are strings.
        var filter = Builders<T>.Filter.Eq("_id", (string)BsonClassMap.LookupClassMap(typeof(T)).IdMemberMap.Getter(item));
        try
        {
            await Collection.ReplaceOneAsync(filter, item, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.IsDuplicateKey())
        {
            throw new DuplicateKeyException(ex.Message, ex);
        }
    }

    public async Task<long> DeleteAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken)
        => (await Collection.DeleteManyAsync(filter, cancellationToken)).DeletedCount;
}
