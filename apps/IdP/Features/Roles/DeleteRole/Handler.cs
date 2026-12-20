// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteRole;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/roles/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteRole")
            .WithTags("Roles");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var id = request.Id;
        var role = await request.Db.Roles.FindAsync(r => r.Id == id, cancellationToken);
        if (role == null)
        {
            return Results.NotFound();
        }

        if (role.BuiltIn)
        {
            return ApiErrors.Validation("A built-in role cannot be deleted.");
        }

        await request.Db.Roles.DeleteAsync(r => r.Id == role.Id, cancellationToken);
        await request.Db.Users.RenameRoleAsync(role.Name, null, cancellationToken);
        await request.Db.Groups.RenameRoleAsync(role.Name, null, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Role deleted", role.Name);
        return Results.NoContent();
    }
}
