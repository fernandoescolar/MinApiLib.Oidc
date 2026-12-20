// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlLogoutSession;

/// <summary>Goes on with the logout that an application asked for, now with the session of the user.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.SamlLogoutSession)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetSamlLogoutSession")
            .WithTags("SAML");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return SamlPages.RunAsync(request.HttpContext, request.Pages, request.Events, () => request.Logout.ContinueAsync(request.HttpContext, request.State));
    }
}
