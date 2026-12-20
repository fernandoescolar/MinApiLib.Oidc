// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DisableTotp;

/// <summary>Turns off the authenticator app: its key and the recovery codes are removed.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/account/totp")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("DisableTotp")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        await request.Users.SetTwoFactorEnabledAsync(user, false);
        user.AuthenticatorKey = null;
        user.RecoveryCodes.Clear();
        await request.Users.UpdateAsync(user);
        await request.Events.RaiseAsync(new AuditEvent("Authenticator disabled", user.Id, user.UserName, user.Id, "TOTP"));
        return Results.NoContent();
    }
}
