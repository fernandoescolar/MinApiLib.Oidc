// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteIdentityProvider;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/identity-providers/{alias}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteIdentityProvider")
            .WithTags("IdentityProviders");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var alias = request.Alias;
        var result = await request.Db.IdentityProviders.DeleteOneAsync(p => p.Alias == alias, cancellationToken);
        if (result.DeletedCount == 0)
        {
            return Results.NotFound();
        }

        await request.Schemes.SyncAsync(cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Identity provider deleted", alias);
        return Results.NoContent();
    }
}
