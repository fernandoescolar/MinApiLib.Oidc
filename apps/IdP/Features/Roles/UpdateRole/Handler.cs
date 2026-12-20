// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateRole;

public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/roles/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("UpdateRole")
            .WithTags("Roles")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var id = request.Id;
        var role = await request.Db.Roles.FindAsync(r => r.Id == id, cancellationToken);
        if (role == null)
        {
            return Results.NotFound();
        }

        var name = request.Body.Name!.Trim();
        if (role.BuiltIn && name != role.Name)
        {
            return ApiErrors.Validation("A built-in role cannot be renamed.", "name");
        }

        var oldName = role.Name;
        role.Name = name;
        role.NormalizedName = name.ToUpperInvariant();
        role.Description = request.Body.Description?.Trim();
        try
        {
            await request.Db.Roles.ReplaceAsync(role, cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            return ApiErrors.Validation("A role with that name already exists.", "name");
        }

        if (oldName != name)
        {
            // The users and groups keep the name: rename it there too.
            await request.Db.Users.RenameRoleAsync(oldName, name, cancellationToken);
            await request.Db.Groups.RenameRoleAsync(oldName, name, cancellationToken);
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Role updated", name);
        var users = await request.Db.Users.CountAsync(u => u.Roles.Contains(name), cancellationToken);
        return Results.Ok(new Response(role.Id, role.Name, role.Description, role.BuiltIn, users));
    }
}
