// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetClient;

/// <summary>The full client model of the server, as JSON, with its secrets listed by fingerprint and, for SAML, its settings.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/clients/{clientId}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetClient")
            .WithTags("Clients");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = await request.Db.Clients.FindAsync(request.ClientId, cancellationToken);
        return client == null ? Results.NotFound() : Results.Json(await ClientProtocols.ToJsonAsync(client, request.Db, cancellationToken), AdminJson.Options);
    }
}
