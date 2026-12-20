// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetIdentityProvider;

public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/identity-providers/{alias}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetIdentityProvider")
            .WithTags("IdentityProviders");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var alias = request.Alias;
        var provider = await request.Db.IdentityProviders.Find(p => p.Alias == alias).FirstOrDefaultAsync(cancellationToken);
        if (provider == null)
        {
            return Results.NotFound();
        }

        return Results.Ok(await Response.FromAsync(provider, request.Db, cancellationToken));
    }
}
