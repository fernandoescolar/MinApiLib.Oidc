// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Server.Pages;

/// <summary>Checks the new passkey and adds it to the signed-in user.</summary>
public sealed record PasskeyRegisterForm() : PostHandlerAsync<PasskeyRegisterForm.Request>("/account/passkey/register")
{
    public readonly record struct Request(
        HttpContext HttpContext,
        [FromForm] string? Credential,
        [FromForm] string? Name,
        [FromServices] IPasskeyHandler<SampleUser> Passkeys,
        [FromServices] UserManager<SampleUser> Users,
        [FromServices] PasskeyState State);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var http = request.HttpContext;
        var user = await PasskeysPage.CurrentUserAsync(http, request.Users);
        if (user == null)
        {
            return Results.Redirect("/account/passkeys");
        }

        var state = request.State.Take(http, PasskeyState.Attestation);
        if (state == null || string.IsNullOrEmpty(request.Credential))
        {
            return PasskeysPage.Redirect("The passkey registration expired. Try again.");
        }

        var result = await request.Passkeys.PerformAttestationAsync(new PasskeyAttestationContext
        {
            HttpContext = http,
            CredentialJson = request.Credential,
            AttestationState = state
        });

        if (!result.Succeeded)
        {
            return PasskeysPage.Redirect($"The passkey was not accepted: {result.Failure.Message}");
        }

        if (result.UserEntity.Id != user.Id)
        {
            return PasskeysPage.Redirect("The passkey was created for another user.");
        }

        result.Passkey.Name = string.IsNullOrWhiteSpace(request.Name) ? $"Passkey of {result.Passkey.CreatedAt:yyyy-MM-dd HH:mm}" : request.Name.Trim();
        await request.Users.AddOrUpdatePasskeyAsync(user, result.Passkey);
        return PasskeysPage.Redirect(message: "Passkey added. Sign out and sign in with it.");
    }
}
