// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>Renders the login page with the client, the providers and the messages.</summary>
public sealed class LoginRenderer(FlowPageRenderer pages, DynamicSchemeManager providers)
{
    public async Task<IResult> RenderAsync(HttpContext http, string? returnUrl, AuthorizationRequest? context, string? error, string? message = null)
    {
        var external = await providers.GetEnabledAsync(http.RequestAborted);
        var allowed = context?.Client.IdentityProviderRestrictions is { Count: > 0 } restrictions
            ? external.Where(p => restrictions.Contains(p.Alias)).ToList()
            : external.Where(p => p.ShowOnLoginPage).ToList();

        // acr_values=idp:<alias> sends the user straight to that provider.
        if (context?.IdP is { } idp && allowed.Any(p => p.Alias == idp) && error == null)
        {
            return Results.Redirect(FlowPages.ExternalChallengeUrl(idp, returnUrl));
        }

        return pages.Render(http, "login", "Sign in", new
        {
            returnUrl,
            clientName = context == null ? null : context.Client.ClientName ?? context.Client.ClientId,
            clientUri = context?.Client.ClientUri,
            logoUri = context?.Client.LogoUri,
            loginHint = context?.LoginHint,
            requiresPasskey = SignIn.RequiresPasskey(context),
            localLogin = context?.Client.EnableLocalLogin ?? true,
            registrationEnabled = pages.Options.Registration.Enabled,
            externalProviders = allowed.Select(p => new { alias = p.Alias, displayName = p.DisplayName, url = FlowPages.ExternalChallengeUrl(p.Alias, returnUrl) }),
            error,
            message
        });
    }
}
