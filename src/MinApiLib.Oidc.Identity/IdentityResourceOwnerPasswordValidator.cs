// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// The resource owner password grant for users of ASP.NET Core Identity. Only clients with
/// <see cref="Client.AllowResourceOwnerPasswordFlow"/> use it.
/// </summary>
/// <remarks>
/// It checks the password with the <see cref="UserManager{TUser}"/>, counts failures towards the lockout, and refuses
/// users that are locked out, not active, or have two-factor authentication: the grant has no way to ask for the
/// second factor, so it would bypass it. Every refusal is the same <c>invalid_grant</c>, so the response does not
/// tell which user names exist.
/// </remarks>
/// <typeparam name="TUser">The user type.</typeparam>
public class IdentityResourceOwnerPasswordValidator<TUser> : IResourceOwnerPasswordValidator
    where TUser : class
{
    private readonly IdentityProfileService<TUser> _profile;
    private readonly TimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="IdentityResourceOwnerPasswordValidator{TUser}"/> class.
    /// </summary>
    public IdentityResourceOwnerPasswordValidator(UserManager<TUser> users, IdentityProfileService<TUser> profile, TimeProvider clock)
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

    /// <inheritdoc />
    public virtual async Task ValidateAsync(ResourceOwnerPasswordValidationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Result = new GrantValidationResult(TokenRequestErrors.InvalidGrant);

        var user = await Users.FindByNameAsync(context.UserName).ConfigureAwait(false);
        if (user == null
            || (Users.SupportsUserLockout && await Users.IsLockedOutAsync(user).ConfigureAwait(false))
            || !await _profile.IsUserActiveAsync(user).ConfigureAwait(false)
            || (Users.SupportsUserTwoFactor && await Users.GetTwoFactorEnabledAsync(user).ConfigureAwait(false)))
        {
            return;
        }

        if (!await Users.CheckPasswordAsync(user, context.Password).ConfigureAwait(false))
        {
            if (Users.SupportsUserLockout)
            {
                await Users.AccessFailedAsync(user).ConfigureAwait(false);
            }

            return;
        }

        if (Users.SupportsUserLockout)
        {
            await Users.ResetAccessFailedCountAsync(user).ConfigureAwait(false);
        }

        context.Result = new GrantValidationResult(
            await Users.GetUserIdAsync(user).ConfigureAwait(false),
            OidcConstants.AuthenticationMethods.Password,
            _clock.GetUtcNow().UtcDateTime);
    }
}
