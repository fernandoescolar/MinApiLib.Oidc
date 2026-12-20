// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetGroup;

/// <summary>A group and its members (the first 500).</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/groups/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetGroup")
            .WithTags("Groups");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var group = await request.Db.Groups.Find(g => g.Id == request.Id).FirstOrDefaultAsync(cancellationToken);
        if (group == null)
        {
            return Results.NotFound();
        }

        var filter = Builders<IdPUser>.Filter.AnyEq(u => u.Groups, group.Id);
        var count = await request.Db.Users.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var members = await request.Db.Users.Find(filter).SortBy(u => u.NormalizedUserName).Limit(500).ToListAsync(cancellationToken);
        return Results.Ok(new Response(
            new ResponseGroup(group.Id, group.Name, group.Description, group.Roles, group.Attributes, count, group.CreatedAt),
            members.Select(m => (ResponseMember)m).ToList()));
    }
}
