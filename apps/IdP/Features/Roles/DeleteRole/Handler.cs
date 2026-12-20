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
        var role = await request.Db.Roles.Find(r => r.Id == id).FirstOrDefaultAsync(cancellationToken);
        if (role == null)
        {
            return Results.NotFound();
        }

        if (role.BuiltIn)
        {
            return ApiErrors.Validation("A built-in role cannot be deleted.");
        }

        await request.Db.Roles.DeleteOneAsync(r => r.Id == role.Id, cancellationToken);
        await request.Db.Users.UpdateManyAsync(Builders<IdPUser>.Filter.AnyEq(u => u.Roles, role.Name), Builders<IdPUser>.Update.Pull(u => u.Roles, role.Name), cancellationToken: cancellationToken);
        await request.Db.Groups.UpdateManyAsync(
            Builders<IdPGroup>.Filter.AnyEq(g => g.Roles, role.Name),
            Builders<IdPGroup>.Update.Pull(g => g.Roles, role.Name),
            cancellationToken: cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Role deleted", role.Name);
        return Results.NoContent();
    }
}
