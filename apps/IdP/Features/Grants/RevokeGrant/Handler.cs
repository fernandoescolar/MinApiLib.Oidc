// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RevokeGrant;

/// <summary>Revokes a grant. It answers the same when the grant does not exist.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/grants/{key}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("RevokeGrant")
            .WithTags("Grants");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await request.Grants.RemoveAsync(request.Key);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Grant revoked", request.Key);
        return Results.NoContent();
    }
}
