// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SyncDirectory;

/// <summary>Compares the users with the directory now.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/directories/{alias}/actions/sync")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<DirectorySyncModel>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("SyncDirectory")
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

        var sync = await request.Sync.RunAsync(directory, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Directory synchronized", alias);
        return Results.Ok(DirectorySyncModel.From(sync));
    }
}
