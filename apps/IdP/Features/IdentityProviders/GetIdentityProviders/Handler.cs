// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetIdentityProviders;

/// <summary>The external identity providers, with how many users have an account of each one linked.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/identity-providers")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IEnumerable<ResponseItem>>()
            .WithName("GetIdentityProviders")
            .WithTags("IdentityProviders");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var providers = await request.Db.IdentityProviders.Find(FilterDefinition<IdentityProviderDocument>.Empty).SortBy(p => p.Order).ThenBy(p => p.DisplayName).ToListAsync(cancellationToken);
        var items = new List<ResponseItem>();
        foreach (var p in providers)
        {
            var linkedUsers = await request.Db.Users.CountDocumentsAsync(Builders<IdPUser>.Filter.ElemMatch(u => u.Logins, l => l.LoginProvider == p.Alias), cancellationToken: cancellationToken);
            items.Add(new ResponseItem(p.Alias, p.DisplayName, p.Enabled, p.Authority, p.ClientId, !string.IsNullOrEmpty(p.ClientSecret), p.Scopes, p.GetClaimsFromUserInfoEndpoint, p.UsePkce,
                p.AutoProvision, p.TrustEmail, p.ShowOnLoginPage, p.Order, p.CallbackPath, p.CreatedAt, p.UpdatedAt, linkedUsers));
        }

        return Results.Ok(items);
    }
}
