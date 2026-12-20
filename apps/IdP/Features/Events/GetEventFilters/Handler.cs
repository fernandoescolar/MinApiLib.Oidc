// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetEventFilters;

/// <summary>The distinct categories and names of the audit log, for its filters.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/events/filters")
{
    private static readonly string[] Types = ["Success", "Failure", "Information", "Error"];

    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .WithName("GetEventFilters")
            .WithTags("Events");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var categories = await request.Db.Events.ListAsync(events => events.Select(e => e.Category).Distinct(), cancellationToken);
        var names = await request.Db.Events.ListAsync(events => events.Select(e => e.Name).Distinct(), cancellationToken);
        return Results.Ok(new Response(
            categories.Order(StringComparer.Ordinal).ToList(),
            names.Order(StringComparer.Ordinal).ToList(),
            Types));
    }
}
