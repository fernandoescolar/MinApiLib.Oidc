// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.EntityFramework;

/// <summary>
/// The ASP.NET Core Identity user store on Entity Framework Core: passwords, e-mail, phone, lockout, TOTP, recovery codes,
/// passkeys, external logins, roles and claims.
/// </summary>
/// <remarks>
/// <para>
/// Every operation uses a context of its own, so a user read here is never tracked: <see cref="UpdateAsync"/> writes it
/// whole, and only if its <see cref="OidcIdentityUser.ConcurrencyStamp"/> has not changed since it was read; otherwise it
/// fails with <c>ConcurrencyFailure</c>.
/// </para>
/// <para>
/// Every member is virtual, so a derived store can change one behavior and keep the rest.
/// </para>
/// </remarks>
/// <typeparam name="TUser">The user type.</typeparam>
/// <typeparam name="TRole">The role type.</typeparam>
/// <typeparam name="TContext">The context with the users and roles.</typeparam>
public class EfUserStore<TUser, TRole, TContext> : OidcUserStoreBase<TUser>
    where TUser : OidcIdentityUser
    where TRole : OidcIdentityRole
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;
    private TContext? _queries;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfUserStore{TUser, TRole, TContext}"/> class.
    /// </summary>
    public EfUserStore(IDbContextFactory<TContext> contexts, EfIdentityOptions options, IDataProtectionProvider dataProtection)
        : base(dataProtection, options?.AuthenticatorKeyProtectionPurpose ?? throw new ArgumentNullException(nameof(options)))
    {
        _contexts = contexts;
    }

    /// <summary>
    /// The users, for LINQ queries through <see cref="UserManager{TUser}.Users"/>.
    /// </summary>
    public override IQueryable<TUser> Users => Query(_queries ??= _contexts.CreateDbContext());

    /// <inheritdoc />
    public override async Task<IdentityResult> CreateAsync(TUser user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        user.CreatedAt = user.UpdatedAt = DateTime.UtcNow;
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        context.Add(user);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateException)
        {
            if (await IsDuplicateAsync(user, cancellationToken))
            {
                return Duplicate();
            }

            throw;
        }
    }

    /// <inheritdoc />
    public override async Task<IdentityResult> UpdateAsync(TUser user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        var expectedStamp = user.ConcurrencyStamp;
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        var stored = await context.Set<TUser>().AsSplitQuery().FirstOrDefaultAsync(u => u.Id == user.Id && u.ConcurrencyStamp == expectedStamp, cancellationToken);
        if (stored == null)
        {
            return ConcurrencyFailure();
        }

        user.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAt = DateTime.UtcNow;
        context.Entry(stored).CurrentValues.SetValues(user);
        Replace(stored.Logins, user.Logins, l => (l.LoginProvider, l.ProviderKey, l.ProviderDisplayName, l.LinkedAt));
        Replace(stored.Claims, user.Claims, c => (c.Type, c.Value));
        Replace(stored.Passkeys, user.Passkeys, p => (Convert.ToBase64String(p.CredentialId), p.Name, p.SignCount, p.IsUserVerified, p.IsBackupEligible, p.IsBackedUp));
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            user.ConcurrencyStamp = expectedStamp;
            return ConcurrencyFailure();
        }
        catch (DbUpdateException)
        {
            user.ConcurrencyStamp = expectedStamp;
            if (await IsDuplicateAsync(user, cancellationToken))
            {
                return Duplicate();
            }

            throw;
        }
    }

    /// <inheritdoc />
    public override async Task<IdentityResult> DeleteAsync(TUser user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        // The database deletes the logins, passkeys and claims with the user.
        await context.Set<TUser>().Where(u => u.Id == user.Id).ExecuteDeleteAsync(cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public override Task<TUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
        => FindAsync(users => users.Where(u => u.Id == userId), cancellationToken);

    /// <inheritdoc />
    public override Task<TUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
        => FindAsync(users => users.Where(u => u.NormalizedUserName == normalizedUserName), cancellationToken);

    /// <inheritdoc />
    public override Task<TUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        => FindAsync(users => users.Where(u => u.NormalizedEmail == normalizedEmail), cancellationToken);

    /// <inheritdoc />
    public override Task<TUser?> FindByPasskeyIdAsync(byte[] credentialId, CancellationToken cancellationToken)
        => FindAsync(users => users.Where(u => u.Passkeys.Any(p => p.CredentialId == credentialId)), cancellationToken);

    /// <inheritdoc />
    public override Task<TUser?> FindByLoginAsync(string loginProvider, string providerKey, CancellationToken cancellationToken)
        => FindAsync(users => users.Where(u => u.Logins.Any(l => l.LoginProvider == loginProvider && l.ProviderKey == providerKey)), cancellationToken);

    /// <inheritdoc />
    public override async Task<IList<TUser>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        var name = await FindRoleNameAsync(roleName, cancellationToken);
        if (name == null)
        {
            return [];
        }

        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        return await Query(context).Where(u => u.Roles.Contains(name)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override async Task<IList<TUser>> GetUsersForClaimAsync(Claim claim, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(claim);
        var (type, value) = (claim.Type, claim.Value);
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        return await Query(context).Where(u => u.Claims.Any(c => c.Type == type && c.Value == value)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task<string?> FindRoleNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
    {
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<TRole>().Where(r => r.NormalizedName == normalizedRoleName).Select(r => r.Name).FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _queries?.Dispose();
            _queries = null;
        }

        base.Dispose(disposing);
    }

    private static IQueryable<TUser> Query(TContext context) => context.Set<TUser>().AsNoTracking().AsSplitQuery();

    private async Task<TUser?> FindAsync(Func<IQueryable<TUser>, IQueryable<TUser>> filter, CancellationToken cancellationToken)
    {
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        return await filter(Query(context)).OrderBy(u => u.Id).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Rewrites the rows of a list only when it changed.</summary>
    private static void Replace<TItem, TKey>(List<TItem> stored, List<TItem> wanted, Func<TItem, TKey> key)
    {
        if (!stored.Select(key).Order().SequenceEqual(wanted.Select(key).Order()))
        {
            stored.Clear();
            stored.AddRange(wanted);
        }
    }

    // The providers report a broken unique index in their own way, so look for the other user.
    private async Task<bool> IsDuplicateAsync(TUser user, CancellationToken cancellationToken)
    {
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<TUser>().AnyAsync(
            u => u.Id != user.Id && (u.NormalizedUserName == user.NormalizedUserName || (user.NormalizedEmail != null && u.NormalizedEmail == user.NormalizedEmail)),
            cancellationToken);
    }

    private static IdentityResult Duplicate()
        => IdentityResult.Failed(new IdentityError { Code = "DuplicateUserName", Description = "A user with that name or e-mail already exists." });

    private static IdentityResult ConcurrencyFailure()
        => IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure", Description = "The user was changed by somebody else. Reload and try again." });
}
