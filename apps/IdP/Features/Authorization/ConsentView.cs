// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The consent page, shown by the consent and the device flow pages.</summary>
public static class ConsentView
{
    public static IResult Render(FlowPageRenderer pages, HttpContext http, string returnUrl, Client client,
        MinApiLib.Oidc.Server.Core.ResourceValidation.ResourceValidationResult resources, string? error, string? userCode = null)
        => pages.Render(http, "consent", "Consent", new
        {
            returnUrl,
            userCode,
            client = new { name = client.ClientName ?? client.ClientId, uri = client.ClientUri, logoUri = client.LogoUri, description = client.Description },
            allowRemember = client.AllowRememberConsent,
            identityScopes = resources.Resources.IdentityResources.Select(r => Scope(r.Name, r.DisplayName, r.Description, r.Required, r.Emphasize)),
            apiScopes = resources.ParsedScopes
                .Select(p => (parsed: p, scope: resources.Resources.ApiScopes.FirstOrDefault(s => s.Name == p.ParsedName)))
                .Where(x => x.scope != null)
                .Select(x => Scope(x.parsed.RawValue, x.scope!.DisplayName ?? x.parsed.RawValue, x.scope.Description, x.scope.Required, x.scope.Emphasize)),
            offlineAccess = resources.Resources.OfflineAccess,
            userName = http.User.FindFirst(JwtClaimTypes.Name)?.Value ?? http.User.FindFirst(JwtClaimTypes.PreferredUserName)?.Value,
            error
        });

    private static object Scope(string value, string? displayName, string? description, bool required, bool emphasize)
        => new { value, displayName = displayName ?? value, description, required, emphasize };
}
