// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostMfaForm;

/// <summary>
/// Checks the second factor: a code of the authenticator app, which works once, or a recovery code. The failures count
/// for the lockout together with the ones of the password.
/// </summary>
public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.LoginMfa)
{
    /// <summary>The time Identity accepts a code for: a few steps of 30 seconds before and after its own.</summary>
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);

    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostMfaForm")
            .WithTags("SignIn")
            .RequireRateLimiting(RateLimits.SignIn);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        using var turn = request.Mfa.Peek(http) is { } waiting ? await request.Gate.EnterAsync(waiting.UserId, cancellationToken) : null;
        if (await request.Mfa.FindAsync(http, request.Users) is not var (pending, user))
        {
            return Results.Redirect(PageRoutes.Login);
        }

        if (await request.Users.IsLockedOutAsync(user))
        {
            request.Mfa.Clear(http);
            return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.Locked));
        }

        var code = (request.Code ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        var recovery = request.Recovery == true;
        var valid = recovery
            ? (await request.Users.RedeemTwoFactorRecoveryCodeAsync(user, code)).Succeeded
            : await request.Users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code)
                && await request.Used.TryAddAsync("IdP.Totp", user.Id + ":" + code, request.Time.GetUtcNow() + CodeLifetime, cancellationToken);

        if (!valid)
        {
            await request.Users.AccessFailedAsync(user);
            await request.Events.RaiseAsync(new UserLoginFailureEvent(user.UserName, recovery ? "invalid recovery code" : "invalid second factor"));
            if (await request.Users.IsLockedOutAsync(user))
            {
                request.Mfa.Clear(http);
                return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.Locked));
            }

            return MfaView.Render(request.Pages, http, user, recovery ? "That recovery code is not valid." : "That code is not valid. Codes change every 30 seconds.");
        }

        request.Mfa.Clear(http);
        await request.Users.ResetAccessFailedCountAsync(user);
        await (pending.Provider == null
            ? SignIn.WithPasswordAndTotpAsync(http, user, request.Db, request.Events)
            : SignIn.WithExternalProviderAndTotpAsync(http, user, pending.Provider, request.Db, request.Events));

        var context = pending.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(pending.ReturnUrl);
        return SignIn.Return(pending.ReturnUrl, context);
    }
}
