// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteApiScope;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/api-scopes/{name}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteApiScope")
            .WithTags("ApiScopes");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        var result = await request.Db.ApiScopes.DeleteOneAsync(s => s.Name == name, cancellationToken);
        if (result.DeletedCount == 0)
        {
            return Results.NotFound();
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "API scope deleted", name);
        return Results.NoContent();
    }
}
