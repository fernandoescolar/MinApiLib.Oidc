// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetOwnEvents;

/// <summary>The user's own recent activity: its last 50 events.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/account/events")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces<IEnumerable<ResponseItem>>()
            .WithName("GetOwnEvents")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sub = request.HttpContext.User.GetSubjectId();
        var events = await request.Db.Events.ListAsync(all => all.Where(e => e.SubjectId == sub).OrderByDescending(e => e.TimeStamp).Take(50), cancellationToken);
        return Results.Ok(events.Select(e => (ResponseItem)e));
    }
}
