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

        var search = new EventSearch(
            request.Category, request.Type, request.Name, request.SubjectId, request.ClientId, request.Q, request.From?.ToUniversalTime(), request.To?.ToUniversalTime());
        var page = await request.Db.Events.SearchAsync(search, Paging.Skip(request.Page, request.PageSize), Paging.Size(request.PageSize), cancellationToken);
        return Results.Ok(new Page<ResponseItem>(page.Items.Select(e => (ResponseItem)e).ToList(), page.Total, Paging.Number(request.Page), Paging.Size(request.PageSize)));
    }
}
