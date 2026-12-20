// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetEvents;

/// <summary>A page of the audit log, newest first, with filters.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/events")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Page<ResponseItem>>()
            .WithName("GetEvents")
            .WithTags("Events");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var f = Builders<EventDocument>.Filter;
        var filters = new List<FilterDefinition<EventDocument>>();
        if (!string.IsNullOrEmpty(request.Category))
        {
            filters.Add(f.Eq(e => e.Category, request.Category));
        }

        if (!string.IsNullOrEmpty(request.Type))
        {
            filters.Add(f.Eq(e => e.EventType, request.Type));
        }

        if (!string.IsNullOrEmpty(request.Name))
        {
            filters.Add(f.Eq(e => e.Name, request.Name));
        }

        if (!string.IsNullOrEmpty(request.SubjectId))
        {
            filters.Add(f.Eq(e => e.SubjectId, request.SubjectId));
        }

        if (!string.IsNullOrEmpty(request.ClientId))
        {
            filters.Add(f.Eq(e => e.ClientId, request.ClientId));
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var regex = new BsonRegularExpression(Regex.Escape(request.Q.Trim()), "i");
            filters.Add(f.Or(f.Regex(e => e.Username, regex), f.Regex(e => e.Message, regex), f.Regex(e => e.Name, regex), f.Regex(e => e.RemoteIpAddress, regex)));
        }

        if (request.From is { } from)
        {
            filters.Add(f.Gte(e => e.TimeStamp, from.ToUniversalTime()));
        }

        if (request.To is { } to)
        {
            filters.Add(f.Lte(e => e.TimeStamp, to.ToUniversalTime()));
        }

        var filter = filters.Count == 0 ? FilterDefinition<EventDocument>.Empty : f.And(filters);
        var total = await request.Db.Events.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var events = await request.Db.Events.Find(filter).SortByDescending(e => e.TimeStamp).Page(request.Page, request.PageSize).ToListAsync(cancellationToken);
        return Results.Ok(new Page<ResponseItem>(events.Select(e => (ResponseItem)e).ToList(), total, Paging.Number(request.Page), Paging.Size(request.PageSize)));
    }
}
