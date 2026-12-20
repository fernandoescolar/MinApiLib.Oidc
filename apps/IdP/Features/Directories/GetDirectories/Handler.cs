// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetDirectories;

public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/directories")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IEnumerable<DirectoryModel>>()
            .WithName("GetDirectories")
            .WithTags("Directories");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var items = new List<DirectoryModel>();
        foreach (var directory in await request.Db.Directories.ListAsync(all => all.OrderBy(d => d.Order).ThenBy(d => d.Alias), cancellationToken))
        {
            items.Add(await DirectoryModel.FromAsync(directory, request.Db, cancellationToken));
        }

        return Results.Ok(items);
    }
}
