// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlLogoutReturn;

/// <summary>Goes back to the application that asked for the logout, with the answer.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.SamlLogoutReturn)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetSamlLogoutReturn")
            .WithTags("SAML");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return SamlPages.RunAsync(request.HttpContext, request.Pages, request.Events, () => request.Logout.ReturnAsync(request.State, cancellationToken));
    }
}
