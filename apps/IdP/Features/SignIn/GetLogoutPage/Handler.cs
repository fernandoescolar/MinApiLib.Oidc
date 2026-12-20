// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLogoutPage;

/// <summary>
/// The end session endpoint redirects here. When the request came from an authenticated client with an
/// <c>id_token_hint</c>, the user is signed out at once; otherwise the page asks first. Then it loads the front-channel
/// logout iframe, which signs the user out of every client of the session, and offers the way back to the client.
/// </summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.Logout)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetLogoutPage")
            .WithTags("SignIn");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        var logout = await request.Interaction.GetLogoutContextAsync(request.LogoutId!);

        if (http.User.Identity?.IsAuthenticated == true && logout.ShowSignoutPrompt)
        {
            return request.Pages.Render(http, "logout", "Sign out", new { prompt = true, logoutId = request.LogoutId });
        }

        return await Logout.SignOutAsync(http, request.LogoutId, request.Interaction, request.Events, request.Pages, request.Saml);
    }
}
