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

        var page = await request.Db.Clients.SearchAsync(request.Q, Paging.Skip(request.Page, request.PageSize), Paging.Size(request.PageSize), cancellationToken);
        var items = page.Items
            .Select(c => new ResponseItem(c.ClientId, c.ClientName, c.Description, c.Enabled, c.AllowedGrantTypes.ToList(),
                c.RequireConsent, c.RequireDPoP, c.ClientSecrets.Count, c.LogoUri, c.ProtocolType))
            .ToList();
        return Results.Ok(new Page<ResponseItem>(items, page.Total, Paging.Number(request.Page), Paging.Size(request.PageSize)));
    }
}
