// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostConsentForm;

/// <summary>Records the user's decision and returns to the authorize endpoint.</summary>
public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.Consent)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostConsentForm")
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

        if (request.Button != "allow")
        {
            await request.Interaction.DenyAuthorizationAsync(context, AuthorizationError.AccessDenied);
            return Results.Redirect(request.ReturnUrl!);
        }

        var consent = Consent.Build(context.ValidatedResources, request.Form["scopes"].OfType<string>().ToArray(), request.Remember == true);
        if (consent == null)
        {
            return ConsentView.Render(request.Pages, request.HttpContext, request.ReturnUrl!, context.Client, context.ValidatedResources, "Choose at least one permission, or deny the request.");
        }

        await request.Interaction.GrantConsentAsync(context, consent);
        return Results.Redirect(request.ReturnUrl!);
    }
}
