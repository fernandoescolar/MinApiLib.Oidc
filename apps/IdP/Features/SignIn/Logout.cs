// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>Signs the user out and shows the signed-out page, with the front-channel logout of the clients.</summary>
public static class Logout
{
    public static async Task<IResult> SignOutAsync(HttpContext http, string? logoutId, IOidcServerInteractionService interaction, IEventService events, FlowPageRenderer pages, SamlLogout saml)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            // Without a logout id, create one now: it captures the clients of the session before the cookie goes.
            logoutId ??= await interaction.CreateLogoutContextAsync();
            await events.RaiseAsync(new UserLogoutSuccessEvent(http.User.GetSubjectId(), http.User.FindFirst(JwtClaimTypes.Name)?.Value ?? string.Empty));
            var clients = await interaction.GetLogoutContextAsync(logoutId!);
            await http.SignOutAsync();

            // The applications of SAML first, one after another. The browser comes back here after the last one.
            if (await saml.BeginAsync(http, logoutId, clients) is { } next)
            {
                return Results.Redirect(next);
            }
        }

        var logout = await interaction.GetLogoutContextAsync(logoutId!);
        return pages.Render("logout", "Signed out", new
        {
            prompt = false,
            postLogoutRedirectUri = logout.PostLogoutRedirectUri,

            // An application of SAML waits for the answer, so nobody has to follow the link.
            returnAutomatically = logout.PostLogoutRedirectUri?.StartsWith(PageRoutes.SamlLogoutReturn, StringComparison.Ordinal) == true,
            clientName = logout.ClientName ?? logout.ClientId,
            signOutIFrameUrl = logout.SignOutIFrameUrl
        });
    }
}
