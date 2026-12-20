// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SignOutUser;

/// <summary>Ends every session of a user: the cookies stop validating, and the refresh tokens and consents are removed.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/users/{id}/actions/sign-out")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("SignOutUser")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        await request.Users.UpdateSecurityStampAsync(user);
        await request.Grants.RemoveAllAsync(new PersistedGrantFilter { SubjectId = user.Id });
        await Audit.RaiseAsync(request.Events, request.HttpContext, "User action: sign-out", "By an administrator", user.Id, user.UserName);
        return Results.NoContent();
    }
}
