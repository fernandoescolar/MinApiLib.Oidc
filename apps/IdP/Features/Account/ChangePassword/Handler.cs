// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.ChangePassword;

/// <summary>
/// Changes the user's password, or sets the first one of a user that signs in another way. The wrong current passwords
/// count for the lockout, and the tokens of the applications end.
/// </summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/account/password")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("ChangePassword")
            .WithTags("Account")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var turn = await request.Gate.EnterAsync(request.HttpContext.User.GetSubjectId(), cancellationToken);
        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null || await request.Users.IsLockedOutAsync(user))
        {
            return ApiErrors.Unauthorized();
        }

        if (user.Directory != null)
        {
            return ApiErrors.Validation("Your password is the one of your organization: change it there.");
        }

        var body = request.Body;
        IdentityResult result;
        if (user.PasswordHash == null)
        {
            result = await request.Users.AddPasswordAsync(user, body.NewPassword!);
        }
        else
        {
            if (string.IsNullOrEmpty(body.CurrentPassword))
            {
                return ApiErrors.Validation("Type your current password.", "currentPassword");
            }

            result = await request.Users.ChangePasswordAsync(user, body.CurrentPassword, body.NewPassword!);
        }

        if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
        {
            await request.Users.AccessFailedAsync(user);
        }

        if (!result.Succeeded)
        {
            return ApiErrors.Identity(result);
        }

        await request.Tokens.RevokeAsync(user);
        await request.Events.RaiseAsync(new AuditEvent("Password changed", user.Id, user.UserName, user.Id, "By the user"));
        return Results.NoContent();
    }
}
