// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateDirectory;

public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/directories")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<DirectoryModel>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .WithName("CreateDirectory")
            .WithTags("Directories");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var alias = request.Body.Alias;
        if (!IdentityProviderDocument.IsValidAlias(alias))
        {
            return ApiErrors.Validation("The alias may only have letters, digits, - and _.", "alias");
        }

        // Users of a directory that was deleted would come back with this one.
        if (await request.Db.Users.AnyAsync(u => u.Directory == alias, cancellationToken) && !await request.Db.Directories.AnyAsync(d => d.Alias == alias, cancellationToken))
        {
            return ApiErrors.Validation("There are users of a deleted directory with that alias.", "alias");
        }

        var directory = new DirectoryDocument { Alias = alias!, DisplayName = string.Empty, Host = string.Empty, BaseDn = string.Empty };
        if (await request.Body.ApplyAsync(directory, request.Connector, request.Db, cancellationToken) is { } error)
        {
            return error;
        }

        try
        {
            await request.Db.Directories.InsertAsync(directory, cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            return ApiErrors.Validation("A directory with that alias already exists.", "alias");
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Directory created", directory.Alias);
        return Results.CreatedAtRoute("GetDirectory", new { alias }, await DirectoryModel.FromAsync(directory, request.Db, cancellationToken));
    }
}
