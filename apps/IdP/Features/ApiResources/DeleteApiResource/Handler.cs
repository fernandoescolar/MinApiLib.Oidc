// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteApiResource;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/api-resources/{name}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteApiResource")
            .WithTags("ApiResources");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        var result = await request.Db.ApiResources.DeleteOneAsync(r => r.Name == name, cancellationToken);
        if (result.DeletedCount == 0)
        {
            return Results.NotFound();
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "API resource deleted", name);
        return Results.NoContent();
    }
}
