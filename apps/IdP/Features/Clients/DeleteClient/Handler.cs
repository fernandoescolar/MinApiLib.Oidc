// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteClient;

/// <summary>Deletes a client and the grants it was given.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/clients/{clientId}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteClient")
            .WithTags("Clients");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clientId = request.ClientId;
        var result = await request.Db.Clients.DeleteOneAsync(c => c.ClientId == clientId, cancellationToken);
        if (result.DeletedCount == 0)
        {
            return Results.NotFound();
        }

        await request.Grants.RemoveAllAsync(new PersistedGrantFilter { ClientId = clientId });
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Client deleted", clientId, clientId: clientId);
        return Results.NoContent();
    }
}
