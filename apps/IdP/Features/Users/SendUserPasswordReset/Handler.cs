// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SendUserPasswordReset;

/// <summary>Sends the user a link to choose a new password.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/users/{id}/actions/send-password-reset")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("SendUserPasswordReset")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        if (user.Directory != null)
        {
            return ApiErrors.Validation("The password of this user is in its directory.");
        }

        if (user.Email == null)
        {
            return ApiErrors.Validation("The user has no e-mail.");
        }

        await request.Emails.SendPasswordResetAsync(request.HttpContext, user);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "User action: send-password-reset", "By an administrator", user.Id, user.UserName);
        return Results.NoContent();
    }
}
