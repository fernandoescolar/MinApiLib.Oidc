// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLoginPage;

/// <summary>
/// The login page. The authorize endpoint redirects here with the authorize request in <c>returnUrl</c>. The user
/// signs in with a password (and a second factor, when enabled), a passkey, or an external provider; when the client
/// asks for <c>acr_values=phr</c>, only with a passkey.
/// </summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.Login)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetLoginPage")
            .WithTags("SignIn");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = request.ReturnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(request.ReturnUrl);
        if (context == null && request.ReturnUrl != null && !SignIn.IsLocal(request.ReturnUrl))
        {
            return Results.Redirect(PageRoutes.Login);
        }

        // Signed in already, and nothing asks for a fresh sign-in: straight back.
        if (request.HttpContext.User.Identity?.IsAuthenticated == true && context == null && request.Error == null)
        {
            return SignIn.Return(request.ReturnUrl, context);
        }

        return await request.Renderer.RenderAsync(request.HttpContext, request.ReturnUrl, context, request.Error, request.Message);
    }
}
