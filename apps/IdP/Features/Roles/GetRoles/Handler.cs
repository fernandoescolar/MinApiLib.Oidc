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

        var roles = await request.Db.Roles.ListAsync(r => r.OrderBy(role => role.NormalizedName), cancellationToken);
        var items = new List<ResponseItem>();
        foreach (var role in roles)
        {
            var users = await request.Db.Users.CountAsync(u => u.Roles.Contains(role.Name), cancellationToken);
            items.Add(new ResponseItem(role.Id, role.Name, role.Description, role.BuiltIn, users));
        }

        return Results.Ok(items);
    }
}
