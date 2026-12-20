// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// Signs a user in to the server once a credential has been checked, and says how: <c>amr</c> (RFC 8176), <c>acr</c>
/// and <c>idp</c> go into the tokens the clients get. Also decides where to go afterwards.
/// </summary>
public static class SignIn
{
    /// <summary>The <c>acr</c> of a phishing-resistant sign-in (a passkey). A client asks for it with <c>acr_values=phr</c>.</summary>
    public const string PhishingResistant = "phr";

    /// <summary>The <c>acr</c> of a sign-in with a second factor. A client asks for it with <c>acr_values=mfa</c>.</summary>
    public const string MultiFactor = "mfa";

    public const string LocalIdentityProvider = IdentityProviderDocument.LocalAlias;

    public static bool RequiresPasskey(AuthorizationRequest? context) => context?.AcrValues.Contains(PhishingResistant) == true;

    public static bool RequiresMfa(AuthorizationRequest? context) => context?.AcrValues.Contains(MultiFactor) == true;

    public static Task WithPasswordAsync(HttpContext http, IdPUser user, IIdPDatabase context, IEventService events)
        => SignInAsync(http, user, ["pwd"], acr: null, LocalIdentityProvider, context, events);

    public static Task WithPasswordAndTotpAsync(HttpContext http, IdPUser user, IIdPDatabase context, IEventService events)
        => SignInAsync(http, user, ["pwd", "otp", "mfa"], MultiFactor, LocalIdentityProvider, context, events);

    /// <summary>
    /// A passkey is a key (<c>hwk</c>, or <c>swk</c> when it is synced between devices) and, when the authenticator verified
    /// the user with a PIN or biometrics, a second factor (<c>mfa</c>); otherwise only user presence (<c>user</c>).
    /// </summary>
    public static Task WithPasskeyAsync(HttpContext http, IdPUser user, UserPasskeyInfo passkey, IIdPDatabase context, IEventService events)
        => SignInAsync(http, user, [passkey.IsBackedUp ? "swk" : "hwk", passkey.IsUserVerified ? "mfa" : "user"], PhishingResistant, LocalIdentityProvider, context, events);

    /// <summary>The second factor of an account that signs in with an external provider.</summary>
    public static Task WithExternalProviderAndTotpAsync(HttpContext http, IdPUser user, string provider, IIdPDatabase context, IEventService events)
        => SignInAsync(http, user, ["external", "otp", "mfa"], MultiFactor, provider, context, events);

    public static Task WithExternalProviderAsync(HttpContext http, IdPUser user, string provider, IIdPDatabase context, IEventService events)
        => SignInAsync(http, user, ["external"], acr: null, provider, context, events);

    /// <summary>Back to the authorize request, or to a page of this server. Anything else could be an open redirect.</summary>
    public static IResult Return(string? returnUrl, AuthorizationRequest? context)
        => context != null || IsLocal(returnUrl) ? Results.Redirect(returnUrl!) : Results.Redirect(PageRoutes.Account);

    /// <summary>Whether it is a path of this server. A browser ignores tabs and line breaks, so with one of them it may not be.</summary>
    public static bool IsLocal(string? url)
        => url is { Length: > 0 } && url[0] == '/' && (url.Length == 1 || (url[1] != '/' && url[1] != '\\')) && !url.Any(char.IsControl);

    private static async Task SignInAsync(HttpContext http, IdPUser user, string[] amr, string? acr, string idp, IIdPDatabase context, IEventService events)
    {
        var sessions = http.RequestServices.GetRequiredService<IdentitySessionUserFactory<IdPUser>>();
        var principal = await sessions.CreateAsync(user, amr, acr, idp);

        // Roles granted through groups also count for the consoles' admin check.
        var groups = await context.GroupsOfAsync(user, http.RequestAborted);
        foreach (var role in user.EffectiveRoles(groups))
        {
            principal.AdditionalClaims.Add(new Claim(JwtClaimTypes.Role, role));
        }

        await http.SignInAsync(principal);
        await context.Users.SetLastSignInAsync(user.Id, DateTime.UtcNow, http.RequestAborted);
        await events.RaiseAsync(new UserLoginSuccessEvent(user.UserName, user.Id, user.DisplayName, interactive: true));
    }
}
