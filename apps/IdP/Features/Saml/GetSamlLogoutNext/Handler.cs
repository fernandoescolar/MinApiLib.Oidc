// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlLogoutNext;

/// <summary>Goes to the next application of a logout.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.SamlLogoutNext)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetSamlLogoutNext")
            .WithTags("SAML");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return SamlPages.RunAsync(request.HttpContext, request.Pages, request.Events, () => request.Logout.NextAsync(request.HttpContext));
    }
}
