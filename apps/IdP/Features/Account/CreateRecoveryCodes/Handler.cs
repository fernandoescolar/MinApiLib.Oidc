// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateRecoveryCodes;

/// <summary>Replaces the recovery codes of the user's second factor.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/account/recovery-codes")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces<Response>()
            .ProducesValidationProblem()
            .WithName("CreateRecoveryCodes")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        if (!user.TwoFactorEnabled)
        {
            return ApiErrors.Validation("Recovery codes need an authenticator app.");
        }

        return Results.Ok(new Response(await request.Users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10)));
    }
}
