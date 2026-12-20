// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteDirectory;

/// <summary>Deletes a directory. Its users stay, and cannot sign in with a password until an administrator sets one.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/directories/{alias}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteDirectory")
            .WithTags("Directories");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var alias = request.Alias;
        if (await request.Db.Directories.DeleteAsync(d => d.Alias == alias, cancellationToken) == 0)
        {
            return Results.NotFound();
        }

        await request.Db.DirectorySyncs.DeleteAsync(s => s.Alias == alias, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Directory deleted", alias);
        return Results.NoContent();
    }
}
