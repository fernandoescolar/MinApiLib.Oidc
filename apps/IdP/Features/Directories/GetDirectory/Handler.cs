// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetDirectory;

public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/directories/{alias}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<DirectoryModel>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetDirectory")
            .WithTags("Directories");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var alias = request.Alias;
        var directory = await request.Db.Directories.FindAsync(d => d.Alias == alias, cancellationToken);
        if (directory == null)
        {
            return Results.NotFound();
        }

        return Results.Ok(await DirectoryModel.FromAsync(directory, request.Db, cancellationToken));
    }
}
