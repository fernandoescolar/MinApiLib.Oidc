// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetVerifyEmailPage;

/// <summary>Confirms an e-mail address from the link in the verification e-mail; with <c>email</c>, changes it too.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/verify-email")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetVerifyEmailPage")
            .WithTags("Registration");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = request.UserId == null ? null : await request.Users.FindByIdAsync(request.UserId);
        if (user == null || request.Token == null)
        {
            return request.Pages.Message("Invalid link", "This verification link is not valid.", PageRoutes.Login, "Go to sign in", error: true);
        }

        var result = request.Email == null
            ? await request.Users.ConfirmEmailAsync(user, request.Token)
            : await request.Users.ChangeEmailAsync(user, request.Email, request.Token);

        if (!result.Succeeded)
        {
            return request.Pages.Message("Invalid link", "This verification link has expired or was already used.", PageRoutes.Login, "Go to sign in", error: true);
        }

        await request.Events.RaiseAsync(new AuditEvent("E-mail verified", user.Id, user.UserName, user.Id, request.Email ?? user.Email ?? string.Empty));
        await request.HttpContext.RefreshIdentitySessionAsync<IdPUser>();
        var signedIn = request.HttpContext.User.Identity?.IsAuthenticated == true;
        return request.Pages.Message("E-mail verified", $"{request.Email ?? user.Email} is verified.",
            signedIn ? PageRoutes.Account : FlowPages.LoginUrl(request.ReturnUrl), signedIn ? "Go to my account" : "Sign in");
    }
}
