// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateDirectory;

public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/directories/{alias}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<DirectoryModel>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("UpdateDirectory")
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

        if (await request.Body.ApplyAsync(directory, request.Connector, request.Db, cancellationToken) is { } error)
        {
            return error;
        }

        await request.Db.Directories.ReplaceAsync(directory, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Directory updated", alias);
        return Results.Ok(await DirectoryModel.FromAsync(directory, request.Db, cancellationToken));
    }
}
