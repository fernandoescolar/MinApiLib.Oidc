// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostPasskeyRequestOptions;

/// <summary>Options to sign in with any passkey of this server (a discoverable credential).</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/login/passkey/options")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostPasskeyRequestOptions")
            .WithTags("SignIn");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var options = await request.Passkeys.MakeRequestOptionsAsync(null, request.HttpContext);
        request.State.Save(request.HttpContext, PasskeyState.Assertion, options.AssertionState ?? throw new InvalidOperationException("No assertion state."));
        return Results.Content(options.RequestOptionsJson, "application/json");
    }
}
