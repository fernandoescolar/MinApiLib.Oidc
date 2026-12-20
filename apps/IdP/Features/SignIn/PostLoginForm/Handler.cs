// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostLoginForm;

/// <summary>
/// Checks the password with ASP.NET Core Identity. Then signs the user in, or, when the account has a second factor,
/// goes to the second-factor page. Binding the form turns on antiforgery validation.
/// </summary>
public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.Login)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostLoginForm")
            .WithTags("SignIn");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        var context = request.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(request.ReturnUrl);
        var clientId = context?.Client.ClientId;
        var username = request.Username?.Trim() ?? string.Empty;

        if (SignIn.RequiresPasskey(context))
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "This application needs a passkey.");
        }

        if (context?.Client.EnableLocalLogin == false)
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "This application does not accept a local sign-in.");
        }

        var user = username.Length == 0 ? null : await request.Users.FindByNameAsync(username) ?? (username.Contains('@') ? await request.Users.FindByEmailAsync(username) : null);
        var checkedByDirectory = false;
        if (user == null && username.Length > 0 && !string.IsNullOrEmpty(request.Password))
        {
            var found = await request.Directories.SignInFirstTimeAsync(username, request.Password, cancellationToken);
            if (found.Outcome is not (DirectoryOutcome.NotFound or DirectoryOutcome.Success or DirectoryOutcome.KnownUser))
            {
                return await FailAsync(request, context, username, found.Outcome);
            }

            user = found.User;
            checkedByDirectory = found.Outcome == DirectoryOutcome.Success;
        }

        if (user == null || string.IsNullOrEmpty(request.Password))
        {
            await request.Events.RaiseAsync(new UserLoginFailureEvent(username, "invalid credentials", clientId: clientId));
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "Invalid user name or password.");
        }

        // The one that left its directory may be back: the directory says it.
        if (!user.Enabled && !user.DisabledByDirectory)
        {
            await request.Events.RaiseAsync(new UserLoginFailureEvent(username, "account disabled", clientId: clientId));
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "This account is disabled.");
        }

        if (await request.Users.IsLockedOutAsync(user))
        {
            await request.Events.RaiseAsync(new UserLoginFailureEvent(username, "locked out", clientId: clientId));
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "Too many failed attempts. The account is locked for a few minutes.");
        }

        if (user.Directory != null)
        {
            var outcome = checkedByDirectory ? DirectoryOutcome.Success : await request.Directories.SignInAsync(user, request.Password, cancellationToken);
            if (outcome != DirectoryOutcome.Success)
            {
                if (outcome == DirectoryOutcome.WrongPassword)
                {
                    await request.Users.AccessFailedAsync(user);
                }

                return await FailAsync(request, context, username, outcome);
            }
        }
        else if (!await request.Users.CheckPasswordAsync(user, request.Password))
        {
            await request.Users.AccessFailedAsync(user);
            await request.Events.RaiseAsync(new UserLoginFailureEvent(username, "invalid credentials", clientId: clientId));
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "Invalid user name or password.");
        }

        if (user.AccessFailedCount > 0)
        {
            await request.Users.ResetAccessFailedCountAsync(user);
        }

        if (request.Options.Value.Registration.RequireEmailVerification && !user.EmailConfirmed)
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "Verify your e-mail address first: open the link we sent you.");
        }

        if (user.TwoFactorEnabled)
        {
            request.Mfa.Save(http, new MfaState.Pending(user.Id, request.ReturnUrl));
            return Results.Redirect(PageRoutes.LoginMfa);
        }

        if (SignIn.RequiresMfa(context))
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context,
                "This application needs a second factor. Add an authenticator app or a passkey in your account, then sign in again.");
        }

        await SignIn.WithPasswordAsync(http, user, request.Db, request.Events);
        return SignIn.Return(request.ReturnUrl, context);
    }

    private static async Task<IResult> FailAsync(Request request, AuthorizationRequest? context, string username, DirectoryOutcome outcome)
    {
        var (reason, message) = outcome switch
        {
            DirectoryOutcome.TooManyAttempts => ("locked out", "Too many failed attempts. The account is locked for a few minutes."),
            DirectoryOutcome.Unavailable => ("directory unavailable", "Your password cannot be checked now. Try again later."),
            DirectoryOutcome.Refused => ("directory user refused", "Your account could not be created or updated. Ask an administrator."),
            _ => ("invalid credentials", "Invalid user name or password.")
        };
        await request.Events.RaiseAsync(new UserLoginFailureEvent(username, reason, clientId: context?.Client.ClientId));
        return await request.Renderer.RenderAsync(request.HttpContext, request.ReturnUrl, context, message);
    }
}
