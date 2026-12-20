// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateGroup;

public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/groups/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("UpdateGroup")
            .WithTags("Groups")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var group = await request.Db.Groups.Find(g => g.Id == request.Id).FirstOrDefaultAsync(cancellationToken);
        if (group == null)
        {
            return Results.NotFound();
        }

        var body = request.Body;
        var name = body.Name!.Trim();
        var error = await RolesAndGroups.CheckAsync(request.Db, body.Roles, null, cancellationToken);
        if (error != null)
        {
            return ApiErrors.Validation(error, "roles");
        }

        group.Name = name;
        group.Description = body.Description?.Trim();
        group.Roles = body.Roles ?? group.Roles;
        group.Attributes = body.Attributes ?? group.Attributes;
        group.UpdatedAt = DateTime.UtcNow;
        try
        {
            await request.Db.Groups.ReplaceOneAsync(g => g.Id == group.Id, group, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return ApiErrors.Validation("A group with that name already exists.", "name");
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Group updated", name);
        var members = await request.Db.Users.CountDocumentsAsync(Builders<IdPUser>.Filter.AnyEq(u => u.Groups, group.Id), cancellationToken: cancellationToken);
        return Results.Ok(new Response(group.Id, group.Name, group.Description, group.Roles, group.Attributes, members, group.CreatedAt));
    }
}
