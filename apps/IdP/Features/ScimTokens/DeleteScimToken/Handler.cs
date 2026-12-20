// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteScimToken;

/// <summary>Revokes a SCIM token: the provisioning system that uses it stops being accepted.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/scim/tokens/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteScimToken")
            .WithTags("ScimTokens");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var id = request.Id;
        var token = await request.Db.ScimTokens.FindOneAndDeleteAsync(t => t.Id == id, cancellationToken: cancellationToken);
        if (token == null)
        {
            return Results.NotFound();
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "SCIM token revoked", token.Name);
        return Results.NoContent();
    }
}
