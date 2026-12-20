// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostSamlSignIn;

/// <summary>Receives a request to sign in from an application, in a form.</summary>
public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.SamlSignIn)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostSamlSignIn")
            .WithTags("SAML")
            // The form is of another site. The message says who sends it.
            .DisableAntiforgery();

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return SamlPages.RunAsync(request.HttpContext, request.Pages, request.Events, async () =>
            Results.Redirect(await request.SignIn.ReceiveAsync(SamlMessage.FromForm(request.SamlRequest, null, request.RelayState), cancellationToken)));
    }
}
