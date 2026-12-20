// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteTrustedIssuer;

/// <summary>Stops trusting an issuer. Tokens already issued for its assertions live until they expire.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/trusted-issuers")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteTrustedIssuer")
            .WithTags("TrustedIssuers");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var issuer = request.Issuer;
        var result = await request.Db.TrustedIssuers.DeleteOneAsync(i => i.Issuer == issuer, cancellationToken);
        if (result.DeletedCount == 0)
        {
            return Results.NotFound();
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Trusted issuer deleted", issuer!);
        return Results.NoContent();
    }
}
