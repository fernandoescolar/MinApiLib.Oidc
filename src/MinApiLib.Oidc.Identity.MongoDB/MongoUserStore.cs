// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// The ASP.NET Core Identity user store on MongoDB: passwords, e-mail, phone, lockout, TOTP, recovery codes, passkeys,
/// external logins, roles and claims, all in the user document.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="UpdateAsync"/> writes the whole document back, and only if its <see cref="MongoIdentityUser.ConcurrencyStamp"/>
/// has not changed since it was read; otherwise it fails with <c>ConcurrencyFailure</c>.
/// </para>
/// <para>
/// The TOTP secret is protected with Data Protection and the recovery codes are stored as SHA-256 hashes. The users
/// keep the names of their roles; a role is found by its normalized name in the roles collection.
/// </para>
/// <para>
/// Every member is virtual, so a derived store can change one behavior and keep the rest.
/// </para>
/// </remarks>
/// <typeparam name="TUser">The user type.</typeparam>
/// <typeparam name="TRole">The role type.</typeparam>
public class MongoUserStore<TUser, TRole> :
    IUserPasswordStore<TUser>,
    IUserEmailStore<TUser>,
    IUserPhoneNumberStore<TUser>,
    IUserSecurityStampStore<TUser>,
    IUserLockoutStore<TUser>,
    IUserTwoFactorStore<TUser>,
    IUserAuthenticatorKeyStore<TUser>,
    IUserTwoFactorRecoveryCodeStore<TUser>,
    IUserPasskeyStore<TUser>,
    IUserLoginStore<TUser>,
    IUserRoleStore<TUser>,
    IUserClaimStore<TUser>,
    IQueryableUserStore<TUser>
    where TUser : MongoIdentityUser
    where TRole : MongoIdentityRole
{
    private readonly IMongoCollection<TUser> _users;
    private readonly IMongoCollection<TRole> _roles;
    private readonly IDataProtector _authenticatorKeys;

    /// <summary>
    /// Initializes a new instance of the <see cref="MongoUserStore{TUser, TRole}"/> class.
    /// </summary>
    public MongoUserStore(MongoIdentityCollections<TUser, TRole> collections, MongoIdentityOptions options, IDataProtectionProvider dataProtection)
    {
        ArgumentNullException.ThrowIfNull(collections);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dataProtection);
        _users = collections.Users;
        _roles = collections.Roles;
        _authenticatorKeys = dataProtection.CreateProtector(options.AuthenticatorKeyProtectionPurpose);
    }

    /// <summary>
    /// The users, for LINQ queries through <see cref="UserManager{TUser}.Users"/>.
    /// </summary>
    public virtual IQueryable<TUser> Users => _users.AsQueryable();

    // IUserStore

    /// <inheritdoc />
    public virtual Task<string> GetUserIdAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.Id);

    /// <inheritdoc />
    public virtual Task<string?> GetUserNameAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.UserName);

    /// <inheritdoc />
    public virtual Task SetUserNameAsync(TUser user, string? userName, CancellationToken cancellationToken)
    {
        user.UserName = userName ?? throw new ArgumentNullException(nameof(userName));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<string?> GetNormalizedUserNameAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.NormalizedUserName);

    /// <inheritdoc />
    public virtual Task SetNormalizedUserNameAsync(TUser user, string? normalizedName, CancellationToken cancellationToken)
    {
        user.NormalizedUserName = normalizedName ?? throw new ArgumentNullException(nameof(normalizedName));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual async Task<IdentityResult> CreateAsync(TUser user, CancellationToken cancellationToken)
    {
        try
        {
            user.CreatedAt = user.UpdatedAt = DateTime.UtcNow;
            await _users.InsertOneAsync(user, cancellationToken: cancellationToken);
            return IdentityResult.Success;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return IdentityResult.Failed(new IdentityError { Code = "DuplicateUserName", Description = "A user with that name or e-mail already exists." });
        }
    }

    /// <inheritdoc />
    public virtual async Task<IdentityResult> UpdateAsync(TUser user, CancellationToken cancellationToken)
    {
        var expectedStamp = user.ConcurrencyStamp;
        user.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAt = DateTime.UtcNow;
        try
        {
            var result = await _users.ReplaceOneAsync(u => u.Id == user.Id && u.ConcurrencyStamp == expectedStamp, user, cancellationToken: cancellationToken);
            if (result.MatchedCount == 0)
            {
                user.ConcurrencyStamp = expectedStamp;
                return IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure", Description = "The user was changed by somebody else. Reload and try again." });
            }

            return IdentityResult.Success;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            user.ConcurrencyStamp = expectedStamp;
            return IdentityResult.Failed(new IdentityError { Code = "DuplicateUserName", Description = "A user with that name or e-mail already exists." });
        }
    }

    /// <inheritdoc />
    public virtual async Task<IdentityResult> DeleteAsync(TUser user, CancellationToken cancellationToken)
    {
        await _users.DeleteOneAsync(u => u.Id == user.Id, cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public virtual Task<TUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
        => _users.Find(u => u.Id == userId).FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public virtual Task<TUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
        => _users.Find(u => u.NormalizedUserName == normalizedUserName).FirstOrDefaultAsync(cancellationToken)!;

    // IUserPasswordStore

    /// <inheritdoc />
    public virtual Task SetPasswordHashAsync(TUser user, string? passwordHash, CancellationToken cancellationToken)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<string?> GetPasswordHashAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.PasswordHash);

    /// <inheritdoc />
    public virtual Task<bool> HasPasswordAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.PasswordHash != null);

    // IUserEmailStore

    /// <inheritdoc />
    public virtual Task SetEmailAsync(TUser user, string? email, CancellationToken cancellationToken)
    {
        user.Email = email;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<string?> GetEmailAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.Email);

    /// <inheritdoc />
    public virtual Task<bool> GetEmailConfirmedAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.EmailConfirmed);

    /// <inheritdoc />
    public virtual Task SetEmailConfirmedAsync(TUser user, bool confirmed, CancellationToken cancellationToken)
    {
        user.EmailConfirmed = confirmed;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<TUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        => _users.Find(u => u.NormalizedEmail == normalizedEmail).FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public virtual Task<string?> GetNormalizedEmailAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.NormalizedEmail);

    /// <inheritdoc />
    public virtual Task SetNormalizedEmailAsync(TUser user, string? normalizedEmail, CancellationToken cancellationToken)
    {
        user.NormalizedEmail = normalizedEmail;
        return Task.CompletedTask;
    }

    // IUserPhoneNumberStore

    /// <inheritdoc />
    public virtual Task SetPhoneNumberAsync(TUser user, string? phoneNumber, CancellationToken cancellationToken)
    {
        user.PhoneNumber = phoneNumber;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<string?> GetPhoneNumberAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.PhoneNumber);

    /// <inheritdoc />
    public virtual Task<bool> GetPhoneNumberConfirmedAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.PhoneNumberConfirmed);

    /// <inheritdoc />
    public virtual Task SetPhoneNumberConfirmedAsync(TUser user, bool confirmed, CancellationToken cancellationToken)
    {
        user.PhoneNumberConfirmed = confirmed;
        return Task.CompletedTask;
    }

    // IUserSecurityStampStore

    /// <inheritdoc />
    public virtual Task SetSecurityStampAsync(TUser user, string stamp, CancellationToken cancellationToken)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<string?> GetSecurityStampAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.SecurityStamp);

    // IUserLockoutStore

    /// <inheritdoc />
    public virtual Task<DateTimeOffset?> GetLockoutEndDateAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.LockoutEnd);

    /// <inheritdoc />
    public virtual Task SetLockoutEndDateAsync(TUser user, DateTimeOffset? lockoutEnd, CancellationToken cancellationToken)
    {
        user.LockoutEnd = lockoutEnd;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<int> IncrementAccessFailedCountAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(++user.AccessFailedCount);

    /// <inheritdoc />
    public virtual Task ResetAccessFailedCountAsync(TUser user, CancellationToken cancellationToken)
    {
        user.AccessFailedCount = 0;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<int> GetAccessFailedCountAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.AccessFailedCount);

    /// <inheritdoc />
    public virtual Task<bool> GetLockoutEnabledAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.LockoutEnabled);

    /// <inheritdoc />
    public virtual Task SetLockoutEnabledAsync(TUser user, bool enabled, CancellationToken cancellationToken)
    {
        user.LockoutEnabled = enabled;
        return Task.CompletedTask;
    }

    // IUserTwoFactorStore, IUserAuthenticatorKeyStore, IUserTwoFactorRecoveryCodeStore

    /// <inheritdoc />
    public virtual Task SetTwoFactorEnabledAsync(TUser user, bool enabled, CancellationToken cancellationToken)
    {
        user.TwoFactorEnabled = enabled;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<bool> GetTwoFactorEnabledAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.TwoFactorEnabled);

    /// <inheritdoc />
    public virtual Task SetAuthenticatorKeyAsync(TUser user, string key, CancellationToken cancellationToken)
    {
        user.AuthenticatorKey = _authenticatorKeys.Protect(key);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<string?> GetAuthenticatorKeyAsync(TUser user, CancellationToken cancellationToken)
    {
        if (user.AuthenticatorKey == null)
        {
            return Task.FromResult<string?>(null);
        }

        try
        {
            return Task.FromResult<string?>(_authenticatorKeys.Unprotect(user.AuthenticatorKey));
        }
        catch (CryptographicException)
        {
            return Task.FromResult<string?>(null);
        }
    }

    /// <inheritdoc />
    public virtual Task ReplaceCodesAsync(TUser user, IEnumerable<string> recoveryCodes, CancellationToken cancellationToken)
    {
        user.RecoveryCodes = [.. recoveryCodes.Select(HashRecoveryCode)];
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<bool> RedeemCodeAsync(TUser user, string code, CancellationToken cancellationToken)
    {
        var hash = HashRecoveryCode(code);
        return Task.FromResult(user.RecoveryCodes.Remove(hash));
    }

    /// <inheritdoc />
    public virtual Task<int> CountCodesAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.RecoveryCodes.Count);

    private static string HashRecoveryCode(string code)
        => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(code.Replace("-", string.Empty, StringComparison.Ordinal).ToUpperInvariant())));

    // IUserPasskeyStore

    /// <inheritdoc />
    public virtual Task AddOrUpdatePasskeyAsync(TUser user, UserPasskeyInfo passkey, CancellationToken cancellationToken)
    {
        var index = user.Passkeys.FindIndex(p => p.CredentialId.AsSpan().SequenceEqual(passkey.CredentialId));
        var document = MongoUserPasskey.From(passkey);
        if (index < 0)
        {
            user.Passkeys.Add(document);
        }
        else
        {
            document.Name ??= user.Passkeys[index].Name;
            user.Passkeys[index] = document;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<IList<UserPasskeyInfo>> GetPasskeysAsync(TUser user, CancellationToken cancellationToken)
        => Task.FromResult<IList<UserPasskeyInfo>>([.. user.Passkeys.Select(p => p.ToInfo())]);

    /// <inheritdoc />
    public virtual Task<TUser?> FindByPasskeyIdAsync(byte[] credentialId, CancellationToken cancellationToken)
        => _users.Find(Builders<TUser>.Filter.ElemMatch(u => u.Passkeys, p => p.CredentialId == credentialId)).FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public virtual Task<UserPasskeyInfo?> FindPasskeyAsync(TUser user, byte[] credentialId, CancellationToken cancellationToken)
        => Task.FromResult(user.Passkeys.FirstOrDefault(p => p.CredentialId.AsSpan().SequenceEqual(credentialId))?.ToInfo());

    /// <inheritdoc />
    public virtual Task RemovePasskeyAsync(TUser user, byte[] credentialId, CancellationToken cancellationToken)
    {
        user.Passkeys.RemoveAll(p => p.CredentialId.AsSpan().SequenceEqual(credentialId));
        return Task.CompletedTask;
    }

    // IUserLoginStore

    /// <inheritdoc />
    public virtual Task AddLoginAsync(TUser user, UserLoginInfo login, CancellationToken cancellationToken)
    {
        user.Logins.RemoveAll(l => l.LoginProvider == login.LoginProvider && l.ProviderKey == login.ProviderKey);
        user.Logins.Add(new MongoUserLogin { LoginProvider = login.LoginProvider, ProviderKey = login.ProviderKey, ProviderDisplayName = login.ProviderDisplayName });
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task RemoveLoginAsync(TUser user, string loginProvider, string providerKey, CancellationToken cancellationToken)
    {
        user.Logins.RemoveAll(l => l.LoginProvider == loginProvider && l.ProviderKey == providerKey);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<IList<UserLoginInfo>> GetLoginsAsync(TUser user, CancellationToken cancellationToken)
        => Task.FromResult<IList<UserLoginInfo>>([.. user.Logins.Select(l => l.ToInfo())]);

    /// <inheritdoc />
    public virtual Task<TUser?> FindByLoginAsync(string loginProvider, string providerKey, CancellationToken cancellationToken)
        => _users.Find(Builders<TUser>.Filter.ElemMatch(u => u.Logins, l => l.LoginProvider == loginProvider && l.ProviderKey == providerKey))
            .FirstOrDefaultAsync(cancellationToken)!;

    // IUserRoleStore: the user document keeps the role names; the normalized name is resolved through the roles collection.

    /// <inheritdoc />
    public virtual async Task AddToRoleAsync(TUser user, string roleName, CancellationToken cancellationToken)
    {
        var role = await _roles.Find(r => r.NormalizedName == roleName).FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"The role {roleName} does not exist.");
        if (!user.Roles.Contains(role.Name, StringComparer.OrdinalIgnoreCase))
        {
            user.Roles.Add(role.Name);
        }
    }

    /// <inheritdoc />
    public virtual Task RemoveFromRoleAsync(TUser user, string roleName, CancellationToken cancellationToken)
    {
        user.Roles.RemoveAll(r => string.Equals(r, roleName, StringComparison.OrdinalIgnoreCase));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<IList<string>> GetRolesAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult<IList<string>>([.. user.Roles]);

    /// <inheritdoc />
    public virtual Task<bool> IsInRoleAsync(TUser user, string roleName, CancellationToken cancellationToken)
        => Task.FromResult(user.Roles.Any(r => string.Equals(r, roleName, StringComparison.OrdinalIgnoreCase)));

    /// <inheritdoc />
    public virtual async Task<IList<TUser>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        var role = await _roles.Find(r => r.NormalizedName == roleName).FirstOrDefaultAsync(cancellationToken);
        return role == null ? [] : await _users.Find(u => u.Roles.Contains(role.Name)).ToListAsync(cancellationToken);
    }

    // IUserClaimStore

    /// <inheritdoc />
    public virtual Task<IList<Claim>> GetClaimsAsync(TUser user, CancellationToken cancellationToken)
        => Task.FromResult<IList<Claim>>([.. user.Claims.Select(c => c.ToClaim())]);

    /// <inheritdoc />
    public virtual Task AddClaimsAsync(TUser user, IEnumerable<Claim> claims, CancellationToken cancellationToken)
    {
        user.Claims.AddRange(claims.Select(c => new MongoUserClaim { Type = c.Type, Value = c.Value }));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task ReplaceClaimAsync(TUser user, Claim claim, Claim newClaim, CancellationToken cancellationToken)
    {
        foreach (var existing in user.Claims.Where(c => c.Type == claim.Type && c.Value == claim.Value))
        {
            existing.Type = newClaim.Type;
            existing.Value = newClaim.Value;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task RemoveClaimsAsync(TUser user, IEnumerable<Claim> claims, CancellationToken cancellationToken)
    {
        foreach (var claim in claims)
        {
            user.Claims.RemoveAll(c => c.Type == claim.Type && c.Value == claim.Value);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual async Task<IList<TUser>> GetUsersForClaimAsync(Claim claim, CancellationToken cancellationToken)
    {
        var users = await _users
            .Find(Builders<TUser>.Filter.ElemMatch(u => u.Claims, c => c.Type == claim.Type && c.Value == claim.Value))
            .ToListAsync(cancellationToken);
        return users;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases resources. The store holds none of its own.
    /// </summary>
    protected virtual void Dispose(bool disposing)
    {
    }
}
