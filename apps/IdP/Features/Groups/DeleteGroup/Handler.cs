// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteGroup;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/groups/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteGroup")
            .WithTags("Groups");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = await request.Db.Groups.DeleteOneAsync(g => g.Id == request.Id, cancellationToken);
        if (result.DeletedCount == 0)
        {
            return Results.NotFound();
        }

        await request.Db.Users.UpdateManyAsync(
            Builders<IdPUser>.Filter.AnyEq(u => u.Groups, request.Id),
            Builders<IdPUser>.Update.Pull(u => u.Groups, request.Id),
            cancellationToken: cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Group deleted", request.Id);
        return Results.NoContent();
    }
}
