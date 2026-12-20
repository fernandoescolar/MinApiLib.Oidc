// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetApplications;

/// <summary>The clients the user has given access to: remembered consents and refresh tokens.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/account/applications")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces<IEnumerable<ResponseItem>>()
            .WithName("GetApplications")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var grants = await request.Interaction.GetAllUserGrantsAsync();
        var items = new List<ResponseItem>();
        foreach (var grant in grants)
        {
            var client = await request.Clients.FindClientByIdAsync(grant.ClientId);
            items.Add(new ResponseItem(grant.ClientId, client?.ClientName ?? grant.ClientId, client?.ClientUri, client?.LogoUri, grant.Scopes.ToList(),
                grant.CreationTime, grant.Expiration, grant.Description));
        }

        return Results.Ok(items.OrderByDescending(a => a.CreationTime));
    }
}
