// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal sealed class MongoClientRepository(IMongoCollection<Client> clients) : MongoConfigurationRepository<Client>(clients, c => c.ClientId), IClientRepository
{
    public Task<PagedResult<Client>> SearchAsync(string? text, int skip, int take, CancellationToken cancellationToken)
    {
        var f = Builders<Client>.Filter;
        var filter = string.IsNullOrWhiteSpace(text)
            ? f.Empty
            : f.Or(f.Regex(c => c.ClientId, MongoText.Containing(text)), f.Regex(c => c.ClientName, MongoText.Containing(text)));
        return Collection.PageAsync(filter, Builders<Client>.Sort.Ascending(c => c.ClientId), skip, take, cancellationToken);
    }

    public async Task<Dictionary<string, string?>> NamesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken)
    {
        var clients = await Collection.Find(Builders<Client>.Filter.In(c => c.ClientId, ids)).Project(c => new { c.ClientId, c.ClientName }).ToListAsync(cancellationToken);
        return clients.ToDictionary(c => c.ClientId, c => c.ClientName, StringComparer.Ordinal);
    }

    public Task<long> CountAsync(bool? enabled, CancellationToken cancellationToken)
        => Collection.CountDocumentsAsync(enabled == null ? FilterDefinition<Client>.Empty : Builders<Client>.Filter.Eq(c => c.Enabled, enabled), cancellationToken: cancellationToken);
}
