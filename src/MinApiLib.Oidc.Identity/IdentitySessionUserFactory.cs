// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// Creates the server session of a user of ASP.NET Core Identity, with the claim that ties it to the user's
/// security stamp.
/// </summary>
/// <remarks>
/// Sign the user in with <c>HttpContext.SignInAsync(OidcServerUser)</c>. The session carries <c>sub</c>, the display
/// name, <c>preferred_username</c>, <c>email</c>, <c>amr</c>, <c>idp</c>, <c>acr</c> when given, and
/// <see cref="OidcIdentityConstants.SecurityStampClaimType"/>, which <see cref="IdentitySessionValidator{TUser}"/>
/// checks.
/// </remarks>
/// <typeparam name="TUser">The user type.</typeparam>
public class IdentitySessionUserFactory<TUser>
    where TUser : class
{
    private readonly IdentityProfileService<TUser> _profile;
    private readonly TimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="IdentitySessionUserFactory{TUser}"/> class.
    /// </summary>
    public IdentitySessionUserFactory(UserManager<TUser> users, IdentityProfileService<TUser> profile, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(clock);
        Users = users;
        _profile = profile;
        _clock = clock;
    }

    /// <summary>
    /// The user manager.
    /// </summary>
    protected UserManager<TUser> Users { get; }

    /// <summary>
    /// Creates the session user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="authenticationMethods">How the user signed in (<c>amr</c>, RFC 8176), such as <c>pwd</c>.</param>
    /// <param name="authenticationContextClass">The <c>acr</c>, if any.</param>
    /// <param name="identityProvider">The provider the user signed in with; <c>local</c> by default.</param>
    public virtual async Task<OidcServerUser> CreateAsync(
        TUser user,
        IEnumerable<string> authenticationMethods,
        string? authenticationContextClass = null,
        string identityProvider = OidcServerConstants.LocalIdentityProvider)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(authenticationMethods);

        var session = new OidcServerUser(await Users.GetUserIdAsync(user).ConfigureAwait(false))
        {
            DisplayName = await _profile.GetDisplayNameAsync(user).ConfigureAwait(false),
            IdentityProvider = identityProvider,
            AuthenticationMethods = [.. authenticationMethods],
            AuthenticationTime = _clock.GetUtcNow().UtcDateTime
        };

        if (await Users.GetUserNameAsync(user).ConfigureAwait(false) is { Length: > 0 } userName)
        {
            session.AdditionalClaims.Add(new Claim(JwtClaimTypes.PreferredUserName, userName));
        }

        if (Users.SupportsUserEmail && await Users.GetEmailAsync(user).ConfigureAwait(false) is { Length: > 0 } email)
        {
            session.AdditionalClaims.Add(new Claim(JwtClaimTypes.Email, email));
        }

        if (Users.SupportsUserSecurityStamp)
        {
            session.AdditionalClaims.Add(new Claim(OidcIdentityConstants.SecurityStampClaimType, await Users.GetSecurityStampAsync(user).ConfigureAwait(false)));
        }

        if (!string.IsNullOrEmpty(authenticationContextClass))
        {
            session.AdditionalClaims.Add(new Claim(JwtClaimTypes.AuthenticationContextClassReference, authenticationContextClass));
        }

        await AddClaimsAsync(user, session).ConfigureAwait(false);
        return session;
    }

    /// <summary>
    /// Adds claims of the application to the session. Does nothing by default.
    /// </summary>
    protected virtual Task AddClaimsAsync(TUser user, OidcServerUser session) => Task.CompletedTask;
}
