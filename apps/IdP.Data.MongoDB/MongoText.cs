// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal static class MongoText
{
    /// <summary>A pattern for the fields that contain the text, whatever the case.</summary>
    public static BsonRegularExpression Containing(string text) => new(Regex.Escape(text.Trim()), "i");

    public static bool IsDuplicateKey(this MongoWriteException exception) => exception.WriteError.Category == ServerErrorCategory.DuplicateKey;

    public static async Task<PagedResult<T>> PageAsync<T>(this IMongoCollection<T> collection, FilterDefinition<T> filter, SortDefinition<T> sort, int skip, int take, CancellationToken cancellationToken)
    {
        var total = await collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        // A limit of zero is no limit for MongoDB.
        var items = take == 0 ? [] : await collection.Find(filter).Sort(sort).Skip(skip).Limit(take).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, total);
    }
}
