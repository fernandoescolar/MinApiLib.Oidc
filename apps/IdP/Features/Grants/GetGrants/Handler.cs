// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetGrants;

/// <summary>
/// A page of the persisted grants of the server (refresh tokens, reference tokens, authorization codes, consents,
/// device codes), with the user and the client they belong to.
/// </summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/grants")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Page<ResponseItem>>()
            .WithName("GetGrants")
            .WithTags("Grants");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var page = await request.Db.Grants.SearchAsync(
            new GrantSearch(request.SubjectId, request.ClientId, request.Type, request.SessionId), Paging.Skip(request.Page, request.PageSize), Paging.Size(request.PageSize), cancellationToken);
        var grants = page.Items;

        var subjectIds = grants.Select(g => g.SubjectId).OfType<string>().Distinct().ToList();
        var users = subjectIds.Count == 0 ? [] : await request.Db.Users.ListAsync(all => all.Where(u => subjectIds.Contains(u.Id)).Select(u => new { u.Id, u.UserName }), cancellationToken);
        var clientNames = await request.Db.Clients.NamesAsync(grants.Select(g => g.ClientId).Distinct().ToList(), cancellationToken);

        var items = grants.Select(g => new ResponseItem(g.Key, g.Type, g.SubjectId, users.FirstOrDefault(u => u.Id == g.SubjectId)?.UserName, g.SessionId, g.ClientId,
            clientNames.GetValueOrDefault(g.ClientId), g.Description, g.CreationTime, g.Expiration, g.ConsumedTime)).ToList();
        return Results.Ok(new Page<ResponseItem>(items, page.Total, Paging.Number(request.Page), Paging.Size(request.PageSize)));
    }
}
