// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.EnableTotp;

/// <summary>Turns on the authenticator app, once a code of it proves the user has the key.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/account/totp/enable")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces<Response>()
            .WithName("EnableTotp")
            .WithTags("Account")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        var code = request.Body.Code!.Replace(" ", string.Empty, StringComparison.Ordinal);
        if (!await request.Users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code))
        {
            return ApiErrors.Validation("That code is not valid. Codes change every 30 seconds.", "code");
        }

        await request.Users.SetTwoFactorEnabledAsync(user, true);
        var codes = await request.Users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        await request.Events.RaiseAsync(new AuditEvent("Authenticator enabled", user.Id, user.UserName, user.Id, "TOTP"));
        return Results.Ok(new Response(codes));
    }
}
