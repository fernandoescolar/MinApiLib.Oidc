// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal sealed class EfEventRepository(IDbContextFactory<IdPDbContext> contexts) : EfRepository<EventDocument>(contexts), IEventRepository
{
    public override Task InsertAsync(EventDocument item, CancellationToken cancellationToken)
    {
        item.Id = Guid.CreateVersion7().ToString("N");
        return base.InsertAsync(item, cancellationToken);
    }

    public async Task<PagedResult<EventDocument>> SearchAsync(EventSearch search, int skip, int take, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        var events = Query(context);
        if (!string.IsNullOrEmpty(search.Category))
        {
            events = events.Where(e => e.Category == search.Category);
        }

        if (!string.IsNullOrEmpty(search.Type))
        {
            events = events.Where(e => e.EventType == search.Type);
        }

        if (!string.IsNullOrEmpty(search.Name))
        {
            events = events.Where(e => e.Name == search.Name);
        }

        if (!string.IsNullOrEmpty(search.SubjectId))
        {
            events = events.Where(e => e.SubjectId == search.SubjectId);
        }

        if (!string.IsNullOrEmpty(search.ClientId))
        {
            events = events.Where(e => e.ClientId == search.ClientId);
        }

        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var text = search.Text.Trim().ToUpperInvariant();
            events = events.Where(e => e.Username!.ToUpper().Contains(text) || e.Message!.ToUpper().Contains(text) || e.Name.ToUpper().Contains(text) || e.RemoteIpAddress!.ToUpper().Contains(text));
        }

        if (search.From is { } from)
        {
            events = events.Where(e => e.TimeStamp >= from);
        }

        if (search.To is { } to)
        {
            events = events.Where(e => e.TimeStamp <= to);
        }

        return await events.OrderByDescending(e => e.TimeStamp).ThenByDescending(e => e.Id).PageAsync(skip, take, cancellationToken);
    }
}
