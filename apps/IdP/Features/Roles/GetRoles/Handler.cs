// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetRoles;

/// <summary>The roles, with how many users have each one directly.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/roles")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IEnumerable<ResponseItem>>()
            .WithName("GetRoles")
            .WithTags("Roles");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var roles = await request.Db.Roles.Find(FilterDefinition<IdPRole>.Empty).SortBy(r => r.NormalizedName).ToListAsync(cancellationToken);
        var items = new List<ResponseItem>();
        foreach (var role in roles)
        {
            var users = await request.Db.Users.CountDocumentsAsync(Builders<IdPUser>.Filter.AnyEq(u => u.Roles, role.Name), cancellationToken: cancellationToken);
            items.Add(new ResponseItem(role.Id, role.Name, role.Description, role.BuiltIn, users));
        }

        return Results.Ok(items);
    }
}
