// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetIdentityResources;

/// <summary>The identity resources: the server's models, as JSON.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/identity-resources")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IEnumerable<IdentityResource>>()
            .WithName("GetIdentityResources")
            .WithTags("IdentityResources");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var resources = await request.Db.IdentityResources.Find(FilterDefinition<IdentityResource>.Empty).SortBy(r => r.Name).ToListAsync(cancellationToken);
        return Results.Json(resources, AdminJson.Options);
    }
}
