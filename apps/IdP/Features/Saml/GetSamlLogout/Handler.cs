// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlLogout;

/// <summary>Receives a logout message from an application, in the query.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.SamlLogout)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetSamlLogout")
            .WithTags("SAML");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return SamlPages.RunAsync(request.HttpContext, request.Pages, request.Events, async () =>
            Results.Redirect(await request.Logout.ReceiveAsync(SamlMessage.FromQuery(request.HttpContext.Request.QueryString.Value), cancellationToken)));
    }
}
