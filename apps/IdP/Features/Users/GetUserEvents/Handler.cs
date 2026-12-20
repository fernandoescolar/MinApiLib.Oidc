// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetUserEvents;

/// <summary>The last 100 events of a user. It answers an empty list for a user that does not exist.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/users/{id}/events")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IEnumerable<ResponseItem>>()
            .WithName("GetUserEvents")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var events = await request.Db.Events.ListAsync(all => all.Where(e => e.SubjectId == request.Id).OrderByDescending(e => e.TimeStamp).Take(100), cancellationToken);
        return Results.Ok(events.Select(e => (ResponseItem)e));
    }
}
