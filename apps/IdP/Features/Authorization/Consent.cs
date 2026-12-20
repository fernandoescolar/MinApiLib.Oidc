// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

public static class Consent
{
    /// <summary>The scopes the user ticked, plus the required ones and offline access when requested; null when nothing was granted.</summary>
    public static ConsentResponse? Build(MinApiLib.Oidc.Server.Core.ResourceValidation.ResourceValidationResult resources, string[] chosen, bool remember)
    {
        var scopes = new HashSet<string>(chosen, StringComparer.Ordinal);
        foreach (var required in resources.Resources.IdentityResources.Where(r => r.Required).Select(r => r.Name))
        {
            scopes.Add(required);
        }

        foreach (var parsed in resources.ParsedScopes)
        {
            if (resources.Resources.ApiScopes.FirstOrDefault(s => s.Name == parsed.ParsedName)?.Required == true)
            {
                scopes.Add(parsed.RawValue);
            }
        }

        if (resources.Resources.OfflineAccess)
        {
            scopes.Add(OidcConstants.StandardScopes.OfflineAccess);
        }

        // Only what was requested can be granted.
        scopes.IntersectWith(resources.RawScopeValues);
        return scopes.Count == 0 ? null : new ConsentResponse { ScopesValuesConsented = scopes, RememberConsent = remember };
    }
}
