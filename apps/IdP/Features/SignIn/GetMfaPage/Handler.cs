// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetMfaPage;

/// <summary>The second step of the sign-in for accounts with an authenticator app: a TOTP code, or a recovery code.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.LoginMfa)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetMfaPage")
            .WithTags("SignIn");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = request.Mfa.Peek(request.HttpContext);
        var user = pending == null ? null : await request.Users.FindByIdAsync(pending.UserId);
        if (user == null)
        {
            return Results.Redirect(PageRoutes.Login);
        }

        return MfaView.Render(request.Pages, request.HttpContext, user, error: null);
    }
}
