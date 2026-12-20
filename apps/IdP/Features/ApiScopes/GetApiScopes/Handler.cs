// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetApiScopes;

/// <summary>The API scopes: the server's models, as JSON.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/api-scopes")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IEnumerable<ApiScope>>()
            .WithName("GetApiScopes")
            .WithTags("ApiScopes");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var scopes = await request.Db.ApiScopes.Find(FilterDefinition<ApiScope>.Empty).SortBy(s => s.Name).ToListAsync(cancellationToken);
        return Results.Json(scopes, AdminJson.Options);
    }
}
