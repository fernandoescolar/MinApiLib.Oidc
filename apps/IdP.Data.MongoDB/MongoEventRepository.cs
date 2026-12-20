// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal sealed class MongoEventRepository(IMongoCollection<EventDocument> events) : MongoRepository<EventDocument>(events), IEventRepository
{
    private static readonly FilterDefinitionBuilder<EventDocument> F = Builders<EventDocument>.Filter;

    public Task<PagedResult<EventDocument>> SearchAsync(EventSearch search, int skip, int take, CancellationToken cancellationToken)
    {
        var filters = new List<FilterDefinition<EventDocument>> { F.Empty };
        AddEqual(filters, e => e.Category, search.Category);
        AddEqual(filters, e => e.EventType, search.Type);
        AddEqual(filters, e => e.Name, search.Name);
        AddEqual(filters, e => e.SubjectId, search.SubjectId);
        AddEqual(filters, e => e.ClientId, search.ClientId);
        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var text = MongoText.Containing(search.Text);
            filters.Add(F.Or(F.Regex(e => e.Username, text), F.Regex(e => e.Message, text), F.Regex(e => e.Name, text), F.Regex(e => e.RemoteIpAddress, text)));
        }

        if (search.From is { } from)
        {
            filters.Add(F.Gte(e => e.TimeStamp, from));
        }

        if (search.To is { } to)
        {
            filters.Add(F.Lte(e => e.TimeStamp, to));
        }

        return Collection.PageAsync(F.And(filters), Builders<EventDocument>.Sort.Descending(e => e.TimeStamp), skip, take, cancellationToken);
    }

    private static void AddEqual(List<FilterDefinition<EventDocument>> filters, Expression<Func<EventDocument, string?>> field, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            filters.Add(F.Eq(field, value));
        }
    }
}
