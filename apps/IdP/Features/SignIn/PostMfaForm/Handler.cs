// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostMfaForm;

public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.LoginMfa)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostMfaForm")
            .WithTags("SignIn");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        var pending = request.Mfa.Peek(http);
        var user = pending == null ? null : await request.Users.FindByIdAsync(pending.UserId);
        if (user == null)
        {
            return Results.Redirect(PageRoutes.Login);
        }

        var code = (request.Code ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        var recovery = request.Recovery == true;
        var valid = recovery
            ? (await request.Users.RedeemTwoFactorRecoveryCodeAsync(user, code)).Succeeded
            : await request.Users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code);

        if (!valid)
        {
            await request.Users.AccessFailedAsync(user);
            await request.Events.RaiseAsync(new UserLoginFailureEvent(user.UserName, recovery ? "invalid recovery code" : "invalid second factor"));
            if (await request.Users.IsLockedOutAsync(user))
            {
                request.Mfa.Clear(http);
                return Results.Redirect(PageRoutes.LoginWithError("Too many failed attempts. The account is locked for a few minutes."));
            }

            return MfaView.Render(request.Pages, http, user, recovery ? "That recovery code is not valid." : "That code is not valid. Codes change every 30 seconds.");
        }

        request.Mfa.Clear(http);
        await request.Users.ResetAccessFailedCountAsync(user);
        await SignIn.WithPasswordAndTotpAsync(http, user, request.Db, request.Events);

        var context = pending!.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(pending.ReturnUrl);
        return SignIn.Return(pending.ReturnUrl, context);
    }
}
