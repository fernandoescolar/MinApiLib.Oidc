// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteUser;

/// <summary>Deletes a user and the grants it gave. Administrators cannot delete themselves here.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/users/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteUser")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        if (user.Id == request.HttpContext.User.GetSubjectId())
        {
            return ApiErrors.Validation("You cannot delete your own account from here.");
        }

        await request.Grants.RemoveAllAsync(new PersistedGrantFilter { SubjectId = user.Id });
        await request.Users.DeleteAsync(user);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "User deleted", "By an administrator", user.Id, user.UserName);
        return Results.NoContent();
    }
}
