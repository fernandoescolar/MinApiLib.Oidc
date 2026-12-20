// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RemoveGroupMember;

/// <summary>Takes a user out of a group. It answers the same when the user was not a member.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/groups/{id}/members/{userId}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("RemoveGroupMember")
            .WithTags("Groups");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await request.Db.Users.UpdateOneAsync(u => u.Id == request.UserId, Builders<IdPUser>.Update.Pull(u => u.Groups, request.Id), cancellationToken: cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Group member removed", request.Id, request.UserId);
        return Results.NoContent();
    }
}
