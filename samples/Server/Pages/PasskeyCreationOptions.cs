// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Server.Pages;

/// <summary>Options to create a passkey for the signed-in user.</summary>
public sealed record PasskeyCreationOptions() : PostHandlerAsync<PasskeyCreationOptions.Request>("/account/passkey/creation-options")
{
    public readonly record struct Request(
        HttpContext HttpContext,
        IFormCollection Form,
        [FromServices] IPasskeyHandler<SampleUser> Passkeys,
        [FromServices] UserManager<SampleUser> Users,
        [FromServices] PasskeyState State);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var user = await PasskeysPage.CurrentUserAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return Results.Unauthorized();
        }

        // The options exclude the user's passkeys, so an authenticator does not get a second one.
        var options = await request.Passkeys.MakeCreationOptionsAsync(
            new PasskeyUserEntity { Id = user.Id, Name = user.UserName, DisplayName = user.Name },
            request.HttpContext);
        request.State.Save(request.HttpContext, PasskeyState.Attestation, options.AttestationState ?? throw new InvalidOperationException("No attestation state."));
        return Results.Content(options.CreationOptionsJson, "application/json");
    }
}
