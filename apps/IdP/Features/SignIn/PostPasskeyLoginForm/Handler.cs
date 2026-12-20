// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostPasskeyLoginForm;

/// <summary>Checks the passkey the browser used, signs its user in and returns to the authorize request.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/login/passkey")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostPasskeyLoginForm")
            .WithTags("SignIn")
            .RequireRateLimiting(RateLimits.SignIn);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        var context = request.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(request.ReturnUrl);
        var state = request.State.Take(http, PasskeyState.Assertion);
        if (state == null || string.IsNullOrEmpty(request.Credential))
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, "The passkey sign-in expired. Try again.");
        }

        var result = await request.Passkeys.PerformAssertionAsync(new PasskeyAssertionContext
        {
            HttpContext = http,
            CredentialJson = request.Credential,
            AssertionState = state
        });

        if (!result.Succeeded)
        {
            await request.Events.RaiseAsync(new UserLoginFailureEvent("(passkey)", result.Failure.Message, clientId: context?.Client.ClientId));
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, $"The passkey was not accepted: {result.Failure.Message}");
        }

        if (!result.User.Enabled || await request.Users.IsLockedOutAsync(result.User))
        {
            return await request.Renderer.RenderAsync(http, request.ReturnUrl, context, LoginErrors.CannotSignIn);
        }

        // Keep the new signature counter, which reveals cloned authenticators.
        await request.Users.AddOrUpdatePasskeyAsync(result.User, result.Passkey);
        await SignIn.WithPasskeyAsync(http, result.User, result.Passkey, request.Db, request.Events);
        return SignIn.Return(request.ReturnUrl, context);
    }
}
