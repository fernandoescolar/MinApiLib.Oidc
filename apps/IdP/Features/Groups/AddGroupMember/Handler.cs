// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.AddGroupMember;

public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/groups/{id}/members")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("AddGroupMember")
            .WithTags("Groups")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await request.Db.Groups.Find(g => g.Id == request.Id).AnyAsync(cancellationToken))
        {
            return Results.NotFound();
        }

        var userId = request.Body.UserId!;
        var result = await request.Db.Users.UpdateOneAsync(u => u.Id == userId, Builders<IdPUser>.Update.AddToSet(u => u.Groups, request.Id), cancellationToken: cancellationToken);
        if (result.MatchedCount == 0)
        {
            return ApiErrors.Validation("Unknown user.", "userId");
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Group member added", request.Id, userId);
        return Results.NoContent();
    }
}
