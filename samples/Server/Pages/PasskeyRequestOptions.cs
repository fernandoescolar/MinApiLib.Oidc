// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Server.Pages;

/// <summary>Options to sign in with any passkey of this server (a discoverable credential).</summary>
public sealed record PasskeyRequestOptions() : PostHandlerAsync<PasskeyRequestOptions.Request>("/account/passkey/request-options")
{
    public readonly record struct Request(
        HttpContext HttpContext,
        IFormCollection Form,
        [FromServices] IPasskeyHandler<SampleUser> Passkeys,
        [FromServices] PasskeyState State);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var options = await request.Passkeys.MakeRequestOptionsAsync(null, request.HttpContext);
        request.State.Save(request.HttpContext, PasskeyState.Assertion, options.AssertionState ?? throw new InvalidOperationException("No assertion state."));
        return Results.Content(options.RequestOptionsJson, "application/json");
    }
}
