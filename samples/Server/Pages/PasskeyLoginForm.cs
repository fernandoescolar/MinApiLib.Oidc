// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Server.Pages;

/// <summary>Checks the passkey the browser used, signs its user in and returns to the authorize request.</summary>
public sealed record PasskeyLoginForm() : PostHandlerAsync<PasskeyLoginForm.Request>("/account/passkey/login")
{
    public readonly record struct Request(
        HttpContext HttpContext,
        [FromForm] string? Credential,
        [FromForm] string? ReturnUrl,
        [FromServices] IPasskeyHandler<SampleUser> Passkeys,
        [FromServices] UserManager<SampleUser> Users,
        [FromServices] PasskeyState State,
        [FromServices] IOidcServerInteractionService Interaction,
        [FromServices] IAntiforgery Antiforgery,
        [FromServices] SpaPages Spa);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var http = request.HttpContext;
        var context = request.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(request.ReturnUrl);
        var state = request.State.Take(http, PasskeyState.Assertion);
        if (state == null || string.IsNullOrEmpty(request.Credential))
        {
            return LoginPage.Render(http, request.Spa, request.Antiforgery, request.ReturnUrl, context, "The passkey sign-in expired. Try again.");
        }

        var result = await request.Passkeys.PerformAssertionAsync(new PasskeyAssertionContext
        {
            HttpContext = http,
            CredentialJson = request.Credential,
            AssertionState = state
        });

        if (!result.Succeeded)
        {
            return LoginPage.Render(http, request.Spa, request.Antiforgery, request.ReturnUrl, context, $"The passkey was not accepted: {result.Failure.Message}");
        }

        // Keep the new signature counter, which reveals cloned authenticators.
        await request.Users.AddOrUpdatePasskeyAsync(result.User, result.Passkey);
        await Login.SignInWithPasskeyAsync(http, result.User, result.Passkey);
        return Login.Return(request.ReturnUrl, context);
    }
}
