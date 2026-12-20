// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetUsers;

/// <summary>A page of users, filtered by text, role, group and whether they are enabled.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/users")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Page<ResponseItem>>()
            .WithName("GetUsers")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var page = await request.Db.Users.SearchAsync(new UserSearch(request.Q, request.Role, request.Group, request.Enabled), Paging.Skip(request.Page, request.PageSize), Paging.Size(request.PageSize), cancellationToken);
        return Results.Ok(new Page<ResponseItem>(page.Items.Select(u => (ResponseItem)u).ToList(), page.Total, Paging.Number(request.Page), Paging.Size(request.PageSize)));
    }
}
