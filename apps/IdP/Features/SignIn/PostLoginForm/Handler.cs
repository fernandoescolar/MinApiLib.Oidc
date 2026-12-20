// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostLoginForm;

/// <summary>
/// Checks the password with ASP.NET Core Identity. Then signs the user in, or, when the account has a second factor,
/// goes to the second-factor page. Binding the form turns on antiforgery validation. A wrong sign-in always gets the
/// same answer: the reason is in the events, for the administrator.
/// </summary>
public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.Login)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostLoginForm")
            .WithTags("SignIn")
            .RequireRateLimiting(RateLimits.SignIn);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        var context = request.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(request.ReturnUrl);
        var username = request.Username?.Trim() ?? string.Empty;

        if (SignIn.RequiresPasskey(context))
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "This application needs a passkey.");
        }

        if (context?.Client.EnableLocalLogin == false)
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "This application does not accept a local sign-in.");
        }

        var user = await FindAsync(request.Users, username);
        using var turn = user == null ? null : await request.Gate.EnterAsync(user.Id, cancellationToken);
        if (user != null)
        {
            // Again, with the failures of the ones that were before.
            user = await request.Users.FindByIdAsync(user.Id);
        }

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
            CheckNothing(request.Users, request.Password);
            return await RefuseAsync(request, context, username, "invalid credentials", LoginErrors.Invalid);
        }

        if (await request.Users.IsLockedOutAsync(user))
        {
            CheckNothing(request.Users, request.Password);
            return await RefuseAsync(request, context, username, "locked out", LoginErrors.Invalid);
        }

        // The one that left its directory may be back: the directory says it.
        if (!user.Enabled && !user.DisabledByDirectory && user.Directory != null)
        {
            return await RefuseAsync(request, context, username, "account disabled", LoginErrors.Invalid);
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
            return await RefuseAsync(request, context, username, "invalid credentials", LoginErrors.Invalid);
        }

        if (!user.Enabled && !user.DisabledByDirectory)
        {
            // Only for who knows the password.
            return await RefuseAsync(request, context, username, "account disabled", "This account is disabled.");
        }

        // With a second factor, the failures are forgotten when it is right too: the password alone must not give more guesses of it.
        if (user.AccessFailedCount > 0 && !user.TwoFactorEnabled)
        {
            await request.Users.ResetAccessFailedCountAsync(user);
        }

        if (request.Options.Value.Registration.RequireEmailVerification && !user.EmailConfirmed)
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "Verify your e-mail address first: open the link we sent you.");
        }

        if (user.TwoFactorEnabled)
        {
            request.Mfa.Save(http, user, provider: null, request.ReturnUrl);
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

    private static async Task<IdPUser?> FindAsync(UserManager<IdPUser> users, string username)
        => username.Length == 0 ? null : await users.FindByNameAsync(username) ?? (username.Contains('@') ? await users.FindByEmailAsync(username) : null);

    /// <summary>Takes as long as checking a password, so the time does not tell that there was nothing to check.</summary>
    private static void CheckNothing(UserManager<IdPUser> users, string? password)
        => users.PasswordHasher.HashPassword(new IdPUser(), password ?? string.Empty);

    private static Task<IResult> FailAsync(Request request, AuthorizationRequest? context, string username, DirectoryOutcome outcome)
    {
        var (reason, message) = outcome switch
        {
            DirectoryOutcome.TooManyAttempts => ("locked out", LoginErrors.Invalid),
            DirectoryOutcome.Unavailable => ("directory unavailable", "Your password cannot be checked now. Try again later."),
            DirectoryOutcome.Refused => ("directory user refused", "Your account could not be created or updated. Ask an administrator."),
            _ => ("invalid credentials", LoginErrors.Invalid)
        };
        return RefuseAsync(request, context, username, reason, message);
    }

    private static async Task<IResult> RefuseAsync(Request request, AuthorizationRequest? context, string username, string reason, string message)
    {
        await request.Events.RaiseAsync(new UserLoginFailureEvent(username, reason, clientId: context?.Client.ClientId));
        return await request.Renderer.RenderAsync(request.HttpContext, request.ReturnUrl, context, message);
    }
}
