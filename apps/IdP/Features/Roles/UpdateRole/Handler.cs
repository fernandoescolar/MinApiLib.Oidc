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
        var role = await request.Db.Roles.Find(r => r.Id == id).FirstOrDefaultAsync(cancellationToken);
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
            await request.Db.Roles.ReplaceOneAsync(r => r.Id == role.Id, role, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return ApiErrors.Validation("A role with that name already exists.", "name");
        }

        if (oldName != name)
        {
            // The users and groups keep the name: rename it there too.
            await request.Db.Users.UpdateManyAsync(Builders<IdPUser>.Filter.AnyEq(u => u.Roles, oldName), Builders<IdPUser>.Update.Set("Roles.$", name), cancellationToken: cancellationToken);
            await request.Db.Groups.UpdateManyAsync(Builders<IdPGroup>.Filter.AnyEq(g => g.Roles, oldName), Builders<IdPGroup>.Update.Set("Roles.$", name), cancellationToken: cancellationToken);
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Role updated", name);
        var users = await request.Db.Users.CountDocumentsAsync(Builders<IdPUser>.Filter.AnyEq(u => u.Roles, name), cancellationToken: cancellationToken);
        return Results.Ok(new Response(role.Id, role.Name, role.Description, role.BuiltIn, users));
    }
}
