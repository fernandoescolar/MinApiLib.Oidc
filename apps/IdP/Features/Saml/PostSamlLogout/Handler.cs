// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostSamlLogout;

/// <summary>Receives a logout message from an application, in a form.</summary>
public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.SamlLogout)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostSamlLogout")
            .WithTags("SAML")
            // The form is of another site. The message says who sends it.
            .DisableAntiforgery();

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return SamlPages.RunAsync(request.HttpContext, request.Pages, request.Events, async () =>
            Results.Redirect(await request.Logout.ReceiveAsync(SamlMessage.FromForm(request.SamlRequest, request.SamlResponse, request.RelayState), cancellationToken)));
    }
}
