// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetApiResources;

/// <summary>The API resources: the server's models, as JSON, with their secrets listed by fingerprint.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/api-resources")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .WithName("GetApiResources")
            .WithTags("ApiResources");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var resources = await request.Db.ApiResources.Find(FilterDefinition<ApiResource>.Empty).SortBy(r => r.Name).ToListAsync(cancellationToken);
        return Results.Json(new JsonArray(resources.Select(r => (JsonNode)AdminJson.With(r, r.ApiSecrets)).ToArray()), AdminJson.Options);
    }
}
