// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlSignIn;

/// <summary>Receives a request to sign in from an application, in the query.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.SamlSignIn)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetSamlSignIn")
            .WithTags("SAML");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return SamlPages.RunAsync(request.HttpContext, request.Pages, request.Events, async () =>
            Results.Redirect(await request.SignIn.ReceiveAsync(SamlMessage.FromQuery(request.HttpContext.Request.QueryString.Value), cancellationToken)));
    }
}
