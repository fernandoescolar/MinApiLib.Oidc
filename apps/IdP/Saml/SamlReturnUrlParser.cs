// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>Lets the login page know the application of SAML the user signs in to, and what it asks for.</summary>
public sealed class SamlReturnUrlParser(SamlState states, SamlApplications applications) : IReturnUrlParser
{
    private const string Prefix = PageRoutes.SamlSignInCallback + "?request=";

    public async Task<AuthorizationRequest?> ParseAsync(string returnUrl)
    {
        if (!IsValidReturnUrl(returnUrl)
            || states.Read<SamlSignInState>(Uri.UnescapeDataString(returnUrl[Prefix.Length..])) is not { } state
            || await applications.FindAsync(state.ClientId, CancellationToken.None) is not var (_, client))
        {
            return null;
        }

        return new AuthorizationRequest
        {
            Client = client,
            RedirectUri = state.Url,
            LoginHint = state.LoginHint,
            PromptModes = state.ForceAuthn ? [OidcPromptLogin] : [],
            AcrValues = state.RequiresMfa ? [SignIn.MultiFactor] : [],
            ValidatedResources = new ResourceValidationResult()
        };
    }

    public bool IsValidReturnUrl(string returnUrl) => returnUrl?.StartsWith(Prefix, StringComparison.Ordinal) == true && SignIn.IsLocal(returnUrl);

    private const string OidcPromptLogin = "login";
}
