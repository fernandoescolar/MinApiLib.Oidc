// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostResetPasswordForm;

/// <summary>Sets the password of the link. What was got with the old one ends: the sessions and the tokens of the applications.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/reset-password")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostResetPasswordForm")
            .WithTags("PasswordReset")
            .RequireRateLimiting(RateLimits.SignIn);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = request.UserId == null ? null : await request.Users.FindByIdAsync(request.UserId);
        if (user is not { Directory: null } || request.Token == null)
        {
            return request.Pages.Message("Invalid link", "This link is not valid.", "/forgot-password", "Ask for a new one", error: true);
        }

        if (string.IsNullOrEmpty(request.Password))
        {
            return ResetPasswordView.Render(request.Pages, request.HttpContext, user.Id, request.Token, "Type the new password.");
        }

        var result = await request.Users.ResetPasswordAsync(user, request.Token, request.Password);
        if (!result.Succeeded)
        {
            var expired = result.Errors.Any(e => e.Code == "InvalidToken");
            return expired
                ? request.Pages.Message("Link expired", "This link has expired or was already used.", "/forgot-password", "Ask for a new one", error: true)
                : ResetPasswordView.Render(request.Pages, request.HttpContext, user.Id, request.Token, string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        if (!user.EmailConfirmed)
        {
            // Following the link proves the address. Until now anybody could have registered it, so the ways to sign in that
            // were added before may be of somebody else.
            user.EmailConfirmed = true;
            user.Passkeys.Clear();
            user.Logins.Clear();
            await request.Users.UpdateAsync(user);
        }

        await request.Tokens.RevokeAsync(user);
        if (await request.Users.IsLockedOutAsync(user))
        {
            await request.Users.SetLockoutEndDateAsync(user, null);
        }

        await request.Events.RaiseAsync(new AuditEvent("Password reset", user.Id, user.UserName, user.Id, "From the e-mail link"));
        return request.Pages.Message("Password changed", "Sign in with your new password.", PageRoutes.Login, "Sign in");
    }
}
