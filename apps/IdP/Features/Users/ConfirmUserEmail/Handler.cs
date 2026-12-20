// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.ConfirmUserEmail;

/// <summary>Marks the e-mail of a user as verified, without the user following a link.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/users/{id}/actions/confirm-email")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("ConfirmUserEmail")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        user.EmailConfirmed = true;
        await request.Users.UpdateAsync(user);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "User action: confirm-email", "By an administrator", user.Id, user.UserName);
        return Results.NoContent();
    }
}
