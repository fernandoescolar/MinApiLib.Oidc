// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// The profile service of the OpenID Connect server for users of ASP.NET Core Identity: the claims the tokens and the
/// userinfo endpoint can carry, and whether the user can still get them.
/// </summary>
/// <remarks>
/// It only uses the <see cref="UserManager{TUser}"/>, so it works with any Identity store, and it adds the claims the
/// store supports. Derive from it to change the display name, the roles, the claims or what "active" means.
/// </remarks>
/// <typeparam name="TUser">The user type.</typeparam>
public class IdentityProfileService<TUser> : IProfileService
    where TUser : class
{
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="IdentityProfileService{TUser}"/> class.
    /// </summary>
    public IdentityProfileService(UserManager<TUser> users, ILogger<IdentityProfileService<TUser>> logger)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(logger);
        Users = users;
        _logger = logger;
    }

    /// <summary>
    /// The user manager.
    /// </summary>
    protected UserManager<TUser> Users { get; }

    /// <inheritdoc />
    public virtual async Task GetProfileDataAsync(ProfileDataRequestContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var subject = context.Subject.GetSubjectId();
        var user = await Users.FindByIdAsync(subject).ConfigureAwait(false);
        if (user == null)
        {
            _logger.ProfileOfUnknownUser(subject);
            return;
        }

        context.AddRequestedClaims(await GetClaimsAsync(user).ConfigureAwait(false));
    }

    /// <inheritdoc />
    public virtual async Task IsActiveAsync(IsActiveContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var user = await Users.FindByIdAsync(context.Subject.GetSubjectId()).ConfigureAwait(false);
        context.IsActive = user != null && await IsUserActiveAsync(user).ConfigureAwait(false);
    }

    /// <summary>
    /// Whether the user can get tokens and keep a session: by default, when it is not locked out.
    /// </summary>
    public virtual async Task<bool> IsUserActiveAsync(TUser user)
        => !(Users.SupportsUserLockout && await Users.IsLockedOutAsync(user).ConfigureAwait(false));

    /// <summary>
    /// Every claim the user can be issued; the requested resources decide which ones a client gets.
    /// </summary>
    /// <remarks>
    /// <c>sub</c>, <c>preferred_username</c> and <c>name</c>; <c>email</c> and <c>email_verified</c>,
    /// <c>phone_number</c> and <c>phone_number_verified</c>, when the user has them; <c>role</c>, one per role; and the
    /// user's own claims.
    /// </remarks>
    public virtual async Task<List<Claim>> GetClaimsAsync(TUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var claims = new List<Claim> { new(JwtClaimTypes.Subject, await Users.GetUserIdAsync(user).ConfigureAwait(false)) };

        var userName = await Users.GetUserNameAsync(user).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(userName))
        {
            claims.Add(new Claim(JwtClaimTypes.PreferredUserName, userName));
        }

        var name = await GetDisplayNameAsync(user).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(name))
        {
            claims.Add(new Claim(JwtClaimTypes.Name, name));
        }

        if (Users.SupportsUserEmail && await Users.GetEmailAsync(user).ConfigureAwait(false) is { Length: > 0 } email)
        {
            claims.Add(new Claim(JwtClaimTypes.Email, email));
            claims.Add(Boolean(JwtClaimTypes.EmailVerified, await Users.IsEmailConfirmedAsync(user).ConfigureAwait(false)));
        }

        if (Users.SupportsUserPhoneNumber && await Users.GetPhoneNumberAsync(user).ConfigureAwait(false) is { Length: > 0 } phone)
        {
            claims.Add(new Claim(JwtClaimTypes.PhoneNumber, phone));
            claims.Add(Boolean(JwtClaimTypes.PhoneNumberVerified, await Users.IsPhoneNumberConfirmedAsync(user).ConfigureAwait(false)));
        }

        claims.AddRange((await GetRolesAsync(user).ConfigureAwait(false)).Select(role => new Claim(JwtClaimTypes.Role, role)));

        if (Users.SupportsUserClaim)
        {
            claims.AddRange(await Users.GetClaimsAsync(user).ConfigureAwait(false));
        }

        return claims;
    }

    /// <summary>
    /// The <c>name</c> claim: by default, the user name.
    /// </summary>
    public virtual Task<string?> GetDisplayNameAsync(TUser user) => Users.GetUserNameAsync(user);

    /// <summary>
    /// The <c>role</c> claims: by default, the user's roles in the store.
    /// </summary>
    public virtual async Task<IEnumerable<string>> GetRolesAsync(TUser user)
        => Users.SupportsUserRole ? await Users.GetRolesAsync(user).ConfigureAwait(false) : [];

    private static Claim Boolean(string type, bool value)
        => new(type, value ? "true" : "false", ClaimValueTypes.Boolean);
}
