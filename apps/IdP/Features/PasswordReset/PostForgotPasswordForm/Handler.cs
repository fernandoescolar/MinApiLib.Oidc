// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostForgotPasswordForm;

/// <summary>Sends the link after the answer, which is the same whether the account exists or not.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/forgot-password")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostForgotPasswordForm")
            .WithTags("PasswordReset")
            .RequireRateLimiting(RateLimits.SignIn);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email?.Trim();
        if (!string.IsNullOrEmpty(email))
        {
            var user = await request.Users.FindByEmailAsync(email) ?? await request.Users.FindByNameAsync(email);
            if (user is { Enabled: true, Email: not null, Directory: null } && await request.Emails.TryBeginAsync(user, cancellationToken))
            {
                await request.Emails.QueuePasswordResetAsync(user);
            }
        }

        return request.Pages.Message("Check your e-mail",
            "If an account exists for that address, we sent it a link to choose a new password.", PageRoutes.Login, "Back to sign in");
    }
}
