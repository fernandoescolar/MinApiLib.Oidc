// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetUser;

/// <summary>A user, with the groups, effective roles, passkeys and linked accounts.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/users/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetUser")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var id = request.Id;
        var user = await request.Db.Users.Find(u => u.Id == id).FirstOrDefaultAsync(cancellationToken);
        if (user == null)
        {
            return Results.NotFound();
        }

        return Results.Ok(await Response.FromAsync(user, request.Db, cancellationToken));
    }
}
