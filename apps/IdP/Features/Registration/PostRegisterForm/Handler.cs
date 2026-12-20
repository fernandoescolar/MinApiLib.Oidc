// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostRegisterForm;

public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.Register)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostRegisterForm")
            .WithTags("Registration")
            .RequireRateLimiting(RateLimits.SignIn);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var options = request.Options.Value;
        if (!options.Registration.Enabled)
        {
            return Results.NotFound();
        }

        var http = request.HttpContext;
        var username = request.Username?.Trim();
        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(request.Password))
        {
            return RegisterView.Render(request.Pages, http, request.ReturnUrl, "User name, e-mail and password are required.", (request.Username, request.Email, request.FirstName, request.LastName));
        }

        if (username.Contains('@') && !string.Equals(username, email, StringComparison.OrdinalIgnoreCase))
        {
            // It may be the address of another, who would find this account when it signs in with it.
            return RegisterView.Render(request.Pages, http, request.ReturnUrl, "The user name can only be an e-mail when it is yours.", (request.Username, request.Email, request.FirstName, request.LastName));
        }

        if (await request.Users.FindByEmailAsync(email) != null)
        {
            return RegisterView.Render(request.Pages, http, request.ReturnUrl, "An account with that e-mail already exists.", (request.Username, request.Email, request.FirstName, request.LastName));
        }

        var user = new IdPUser { UserName = username, Email = email, FirstName = request.FirstName?.Trim(), LastName = request.LastName?.Trim() };
        var result = await request.Users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            return RegisterView.Render(request.Pages, http, request.ReturnUrl, errors, (request.Username, request.Email, request.FirstName, request.LastName));
        }

        await request.Events.RaiseAsync(new AuditEvent("User registered", user.Id, user.UserName, user.Id, "Self-registration"));
        await request.Emails.SendVerificationAsync(http, user, request.ReturnUrl);

        if (options.Registration.RequireEmailVerification)
        {
            return request.Pages.Message("Check your e-mail",
                $"We sent a link to {email}. Open it to verify your address, then sign in.", FlowPages.LoginUrl(request.ReturnUrl), "Back to sign in");
        }

        await SignIn.WithPasswordAsync(http, user, request.Db, request.Events);
        var context = request.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(request.ReturnUrl);
        return SignIn.Return(request.ReturnUrl, context);
    }
}
