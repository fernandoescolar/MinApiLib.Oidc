// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetClients;

/// <summary>A page of clients, filtered by id or name.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/clients")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Page<ResponseItem>>()
            .WithName("GetClients")
            .WithTags("Clients");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var filter = string.IsNullOrWhiteSpace(request.Q)
            ? FilterDefinition<Client>.Empty
            : Builders<Client>.Filter.Or(
                Builders<Client>.Filter.Regex(c => c.ClientId, new BsonRegularExpression(Regex.Escape(request.Q), "i")),
                Builders<Client>.Filter.Regex(c => c.ClientName, new BsonRegularExpression(Regex.Escape(request.Q), "i")));

        var total = await request.Db.Clients.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var clients = await request.Db.Clients.Find(filter).SortBy(c => c.ClientId).Page(request.Page, request.PageSize).ToListAsync(cancellationToken);
        var items = clients
            .Select(c => new ResponseItem(c.ClientId, c.ClientName, c.Description, c.Enabled, c.AllowedGrantTypes.ToList(),
                c.RequireConsent, c.RequireDPoP, c.ClientSecrets.Count, c.LogoUri))
            .ToList();
        return Results.Ok(new Page<ResponseItem>(items, total, Paging.Number(request.Page), Paging.Size(request.PageSize)));
    }
}
