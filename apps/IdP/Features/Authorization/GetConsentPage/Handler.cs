// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetConsentPage;

/// <summary>
/// Asks the user to let a client access the requested resources. The authorize endpoint redirects here when the client
/// requires consent and the user has not given it yet, with the authorize request in <c>returnUrl</c>.
/// </summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.Consent)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetConsentPage")
            .WithTags("Authorization");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = request.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(request.ReturnUrl);
        if (context == null)
        {
            return Results.Redirect(PageRoutes.Error);
        }

        if (request.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            return FlowPages.RedirectToLogin(request.ReturnUrl);
        }

        return ConsentView.Render(request.Pages, request.HttpContext, request.ReturnUrl!, context.Client, context.ValidatedResources, error: null);
    }
}
