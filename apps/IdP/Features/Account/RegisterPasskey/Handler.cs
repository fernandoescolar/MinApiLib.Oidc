// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RegisterPasskey;

/// <summary>Checks the passkey the browser created (the second step after the options) and adds it to the user.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/account/passkeys")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces<Response>()
            .WithName("RegisterPasskey")
            .WithTags("Account")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        var user = await CurrentUser.FindAsync(http, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        var state = request.State.Take(http, PasskeyState.Attestation);
        if (state == null)
        {
            return ApiErrors.Validation("The passkey registration expired. Try again.");
        }

        var result = await request.Passkeys.PerformAttestationAsync(new PasskeyAttestationContext { HttpContext = http, CredentialJson = request.Body.Credential!, AttestationState = state });
        if (!result.Succeeded)
        {
            return ApiErrors.Validation($"The passkey was not accepted: {result.Failure.Message}");
        }

        if (result.UserEntity.Id != user.Id)
        {
            return ApiErrors.Validation("The passkey was created for another user.");
        }

        result.Passkey.Name = string.IsNullOrWhiteSpace(request.Body.Name) ? $"Passkey of {result.Passkey.CreatedAt:yyyy-MM-dd HH:mm}" : request.Body.Name.Trim();
        await request.Users.AddOrUpdatePasskeyAsync(user, result.Passkey);
        await request.Events.RaiseAsync(new AuditEvent("Passkey added", user.Id, user.UserName, user.Id, result.Passkey.Name));
        Response response = OidcUserPasskey.From(result.Passkey);
        return Results.Ok(response);
    }
}
