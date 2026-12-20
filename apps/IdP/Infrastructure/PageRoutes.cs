// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>
/// The paths of the pages that other code links or redirects to. The page slices map these paths, and the OpenID
/// Connect server's <c>UserInteraction</c> options point to them.
/// </summary>
public static class PageRoutes
{
    public const string Login = "/login";
    public const string LoginMfa = "/login/mfa";
    public const string Logout = "/logout";
    public const string Register = "/register";
    public const string Consent = "/consent";
    public const string Device = "/device";
    public const string Error = "/error";
    public const string Setup = "/setup";
    public const string Admin = "/admin";
    public const string Account = "/account";
    public const string AccountLinked = "/account/linked";

    /// <summary>The metadata of this server for the applications of SAML. It is its entity identifier too.</summary>
    public const string SamlMetadata = "/saml/metadata";

    /// <summary>Where the applications of SAML send the requests to sign in.</summary>
    public const string SamlSignIn = "/saml/sso";

    /// <summary>Where a request of SAML goes on, after the login page when the user has to sign in.</summary>
    public const string SamlSignInCallback = "/saml/sso/callback";

    /// <summary>Where a sign-in to an application of SAML starts without a request, with its client id after it.</summary>
    public const string SamlStart = "/saml/start";

    /// <summary>Where the applications of SAML send the logout messages.</summary>
    public const string SamlLogout = "/saml/logout";

    /// <summary>Where the logout that an application of SAML asked for goes on, with the session of the user.</summary>
    public const string SamlLogoutSession = "/saml/logout/session";

    /// <summary>The way from one application of SAML to the next one, while all of them close the session.</summary>
    public const string SamlLogoutNext = "/saml/logout/next";

    /// <summary>The way back to the application of SAML that asked for the logout.</summary>
    public const string SamlLogoutReturn = "/saml/logout/return";

    /// <summary>The login page, showing one of the <see cref="LoginErrors"/>.</summary>
    public static string LoginWithError(string message) => Login + "?error=" + Uri.EscapeDataString(message);

    /// <summary>The login page, even for a user that is signed in, coming back to <paramref name="returnUrl"/> afterwards.</summary>
    public static string LoginAgain(string returnUrl) => LoginWithReturnUrl(returnUrl) + "&prompt=login";

    /// <summary>The login page, coming back to <paramref name="returnUrl"/> after signing in.</summary>
    public static string LoginWithReturnUrl(string? returnUrl)
        => returnUrl == null ? Login : Login + "?returnUrl=" + Uri.EscapeDataString(returnUrl);
}
