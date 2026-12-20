// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetGroups;

/// <summary>The groups, with how many members each one has.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/groups")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IEnumerable<ResponseItem>>()
            .WithName("GetGroups")
            .WithTags("Groups");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var groups = await request.Db.Groups.Find(FilterDefinition<IdPGroup>.Empty).SortBy(g => g.Name).ToListAsync(cancellationToken);
        var items = new List<ResponseItem>();
        foreach (var group in groups)
        {
            var members = await request.Db.Users.CountDocumentsAsync(Builders<IdPUser>.Filter.AnyEq(u => u.Groups, group.Id), cancellationToken: cancellationToken);
            items.Add(new ResponseItem(group.Id, group.Name, group.Description, group.Roles, group.Attributes, members, group.CreatedAt));
        }

        return Results.Ok(items);
    }
}
