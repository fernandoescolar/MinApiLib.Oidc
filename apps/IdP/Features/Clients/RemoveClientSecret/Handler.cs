// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RemoveClientSecret;

/// <summary>Removes a secret of a client, identified by its fingerprint.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/clients/{clientId}/secrets/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("RemoveClientSecret")
            .WithTags("Clients");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = await request.Db.Clients.Find(c => c.ClientId == request.ClientId).FirstOrDefaultAsync(cancellationToken);
        if (client == null)
        {
            return Results.NotFound();
        }

        var id = request.Id;
        var secret = client.ClientSecrets.FirstOrDefault(s => Secrets.Fingerprint(s) == id);
        if (secret == null)
        {
            return Results.NotFound();
        }

        client.ClientSecrets.Remove(secret);
        await request.Db.UpsertAsync(client, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Client secret removed", $"{client.ClientId}: {id}", clientId: client.ClientId);
        return Results.NoContent();
    }
}
