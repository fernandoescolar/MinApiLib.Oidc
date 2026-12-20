// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreatePasskeyCreationOptions;

/// <summary>
/// Options to create a passkey for the signed-in user: the JSON the browser gives to WebAuthn, as ASP.NET Core
/// Identity makes it. The ceremony state travels in an encrypted cookie.
/// </summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/account/passkeys/options")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .WithName("CreatePasskeyCreationOptions")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        var options = await request.Passkeys.MakeCreationOptionsAsync(
            new PasskeyUserEntity { Id = user.Id, Name = user.UserName, DisplayName = user.DisplayName },
            request.HttpContext);
        request.State.Save(request.HttpContext, PasskeyState.Attestation, options.AttestationState ?? throw new InvalidOperationException("No attestation state."));
        return Results.Content(options.CreationOptionsJson, "application/json");
    }
}
