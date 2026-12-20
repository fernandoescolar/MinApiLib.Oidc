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

        var f = Builders<PersistedGrantDocument>.Filter;
        var filters = new List<FilterDefinition<PersistedGrantDocument>>();
        if (!string.IsNullOrEmpty(request.SubjectId))
        {
            filters.Add(f.Eq(g => g.SubjectId, request.SubjectId));
        }

        if (!string.IsNullOrEmpty(request.ClientId))
        {
            filters.Add(f.Eq(g => g.ClientId, request.ClientId));
        }

        if (!string.IsNullOrEmpty(request.Type))
        {
            filters.Add(f.Eq(g => g.Type, request.Type));
        }

        if (!string.IsNullOrEmpty(request.SessionId))
        {
            filters.Add(f.Eq(g => g.SessionId, request.SessionId));
        }

        var filter = filters.Count == 0 ? FilterDefinition<PersistedGrantDocument>.Empty : f.And(filters);
        var total = await request.Oidc.PersistedGrants.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var grants = await request.Oidc.PersistedGrants.Find(filter).SortByDescending(g => g.CreationTime).Page(request.Page, request.PageSize).ToListAsync(cancellationToken);

        var subjectIds = grants.Select(g => g.SubjectId).Where(s => s != null).Distinct().ToList();
        var users = subjectIds.Count == 0 ? [] : await request.Db.Users.Find(u => subjectIds.Contains(u.Id)).Project(u => new { u.Id, u.UserName }).ToListAsync(cancellationToken);
        var clientIds = grants.Select(g => g.ClientId).Distinct().ToList();
        var clients = clientIds.Count == 0 ? [] : await request.Oidc.Clients.Find(c => clientIds.Contains(c.ClientId)).Project(c => new { c.ClientId, c.ClientName }).ToListAsync(cancellationToken);

        var items = grants.Select(g => new ResponseItem(g.Id, g.Type, g.SubjectId, users.FirstOrDefault(u => u.Id == g.SubjectId)?.UserName, g.SessionId, g.ClientId,
            clients.FirstOrDefault(c => c.ClientId == g.ClientId)?.ClientName, g.Description, g.CreationTime, g.Expiration, g.ConsumedTime)).ToList();
        return Results.Ok(new Page<ResponseItem>(items, total, Paging.Number(request.Page), Paging.Size(request.PageSize)));
    }
}
