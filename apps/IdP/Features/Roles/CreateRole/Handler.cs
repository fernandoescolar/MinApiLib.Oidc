// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateRole;

public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/roles")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>(StatusCodes.Status201Created)
            .WithName("CreateRole")
            .WithTags("Roles")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Body.Name!.Trim();
        var role = new IdPRole { Name = name, NormalizedName = name.ToUpperInvariant(), Description = request.Body.Description?.Trim() };
        try
        {
            await request.Db.Roles.InsertOneAsync(role, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return ApiErrors.Validation("A role with that name already exists.", "name");
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Role created", name);

        // There is no endpoint for a single role: the location is where it is updated and deleted.
        Response response = role;
        return Results.Created($"/api/admin/roles/{role.Id}", response);
    }
}
