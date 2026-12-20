// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UnlockUser;

/// <summary>Ends the lockout of a user and forgets its failed sign-ins.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/users/{id}/actions/unlock")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("UnlockUser")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        await request.Users.SetLockoutEndDateAsync(user, null);
        await request.Users.ResetAccessFailedCountAsync(user);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "User action: unlock", "By an administrator", user.Id, user.UserName);
        return Results.NoContent();
    }
}
