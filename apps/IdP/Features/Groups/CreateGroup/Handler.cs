// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateGroup;

public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/groups")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>(StatusCodes.Status201Created)
            .WithName("CreateGroup")
            .WithTags("Groups")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var body = request.Body;
        var name = body.Name!.Trim();
        var error = await RolesAndGroups.CheckAsync(request.Db, body.Roles, null, cancellationToken);
        if (error != null)
        {
            return ApiErrors.Validation(error, "roles");
        }

        var group = new IdPGroup
        {
            Name = name,
            Description = body.Description?.Trim(),
            Roles = body.Roles ?? [],
            Attributes = body.Attributes ?? new Dictionary<string, string>(StringComparer.Ordinal)
        };
        try
        {
            await request.Db.Groups.InsertOneAsync(group, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return ApiErrors.Validation("A group with that name already exists.", "name");
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Group created", name);
        Response response = group;
        return Results.CreatedAtRoute("GetGroup", new { id = group.Id }, response);
    }
}
