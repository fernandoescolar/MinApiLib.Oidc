// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// The ASP.NET Core Identity user store on MongoDB: passwords, e-mail, phone, lockout, TOTP, recovery codes, passkeys,
/// external logins, roles and claims, all in the user document.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="UpdateAsync"/> writes the whole document back, and only if its <see cref="OidcIdentityUser.ConcurrencyStamp"/>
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
public class MongoUserStore<TUser, TRole> : OidcUserStoreBase<TUser>
    where TUser : OidcIdentityUser
    where TRole : OidcIdentityRole
{
    private readonly IMongoCollection<TUser> _users;
    private readonly IMongoCollection<TRole> _roles;

    /// <summary>
    /// Initializes a new instance of the <see cref="MongoUserStore{TUser, TRole}"/> class.
    /// </summary>
    public MongoUserStore(MongoIdentityCollections<TUser, TRole> collections, MongoIdentityOptions options, IDataProtectionProvider dataProtection)
        : base(dataProtection, options?.AuthenticatorKeyProtectionPurpose ?? throw new ArgumentNullException(nameof(options)))
    {
        ArgumentNullException.ThrowIfNull(collections);
        _users = collections.Users;
        _roles = collections.Roles;
    }

    /// <summary>
    /// The users, for LINQ queries through <see cref="UserManager{TUser}.Users"/>.
    /// </summary>
    public override IQueryable<TUser> Users => _users.AsQueryable();

    /// <inheritdoc />
    public override async Task<IdentityResult> CreateAsync(TUser user, CancellationToken cancellationToken)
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
    public override async Task<IdentityResult> UpdateAsync(TUser user, CancellationToken cancellationToken)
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
    public override async Task<IdentityResult> DeleteAsync(TUser user, CancellationToken cancellationToken)
    {
        await _users.DeleteOneAsync(u => u.Id == user.Id, cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public override Task<TUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
        => _users.Find(u => u.Id == userId).FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public override Task<TUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
        => _users.Find(u => u.NormalizedUserName == normalizedUserName).FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public override Task<TUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        => _users.Find(u => u.NormalizedEmail == normalizedEmail).FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public override Task<TUser?> FindByPasskeyIdAsync(byte[] credentialId, CancellationToken cancellationToken)
        => _users.Find(Builders<TUser>.Filter.ElemMatch(u => u.Passkeys, p => p.CredentialId == credentialId)).FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public override Task<TUser?> FindByLoginAsync(string loginProvider, string providerKey, CancellationToken cancellationToken)
        => _users.Find(Builders<TUser>.Filter.ElemMatch(u => u.Logins, l => l.LoginProvider == loginProvider && l.ProviderKey == providerKey))
            .FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public override async Task<IList<TUser>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        var role = await _roles.Find(r => r.NormalizedName == roleName).FirstOrDefaultAsync(cancellationToken);
        return role == null ? [] : await _users.Find(u => u.Roles.Contains(role.Name)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override async Task<IList<TUser>> GetUsersForClaimAsync(Claim claim, CancellationToken cancellationToken)
    {
        var users = await _users
            .Find(Builders<TUser>.Filter.ElemMatch(u => u.Claims, c => c.Type == claim.Type && c.Value == claim.Value))
            .ToListAsync(cancellationToken);
        return users;
    }

    /// <inheritdoc />
    protected override async Task<string?> FindRoleNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
        => (await _roles.Find(r => r.NormalizedName == normalizedRoleName).FirstOrDefaultAsync(cancellationToken))?.Name;
}
