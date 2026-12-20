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

        var filters = new List<FilterDefinition<IdPUser>>();
        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var regex = new BsonRegularExpression(Regex.Escape(request.Q.Trim()), "i");
            filters.Add(Builders<IdPUser>.Filter.Or(
                Builders<IdPUser>.Filter.Regex(u => u.UserName, regex),
                Builders<IdPUser>.Filter.Regex(u => u.Email, regex),
                Builders<IdPUser>.Filter.Regex(u => u.FirstName, regex),
                Builders<IdPUser>.Filter.Regex(u => u.LastName, regex)));
        }

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            filters.Add(Builders<IdPUser>.Filter.AnyEq(u => u.Roles, request.Role));
        }

        if (!string.IsNullOrWhiteSpace(request.Group))
        {
            filters.Add(Builders<IdPUser>.Filter.AnyEq(u => u.Groups, request.Group));
        }

        if (request.Enabled is { } enabled)
        {
            filters.Add(Builders<IdPUser>.Filter.Eq(u => u.Enabled, enabled));
        }

        var filter = filters.Count == 0 ? FilterDefinition<IdPUser>.Empty : Builders<IdPUser>.Filter.And(filters);
        var total = await request.Db.Users.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var users = await request.Db.Users.Find(filter).SortBy(u => u.NormalizedUserName).Page(request.Page, request.PageSize).ToListAsync(cancellationToken);
        return Results.Ok(new Page<ResponseItem>(users.Select(u => (ResponseItem)u).ToList(), total, Paging.Number(request.Page), Paging.Size(request.PageSize)));
    }
}
