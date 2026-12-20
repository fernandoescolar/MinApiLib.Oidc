// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlSignInCallback;

/// <summary>Answers the application, or sends the user to the login page, which comes back here.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.SamlSignInCallback)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetSamlSignInCallback")
            .WithTags("SAML");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return SamlPages.RunAsync(request.HttpContext, request.Pages, request.Events, () => request.SignIn.ContinueAsync(request.HttpContext, request.State));
    }
}
