// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.EntityFramework;

/// <summary>
/// The ASP.NET Core Identity role store on Entity Framework Core.
/// </summary>
/// <typeparam name="TRole">The role type.</typeparam>
/// <typeparam name="TContext">The context with the roles.</typeparam>
public class EfRoleStore<TRole, TContext> : OidcRoleStoreBase<TRole>
    where TRole : OidcIdentityRole
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;
    private TContext? _queries;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfRoleStore{TRole, TContext}"/> class.
    /// </summary>
    public EfRoleStore(IDbContextFactory<TContext> contexts)
    {
        _contexts = contexts;
    }

    /// <summary>
    /// The roles, for LINQ queries through <see cref="RoleManager{TRole}.Roles"/>.
    /// </summary>
    public override IQueryable<TRole> Roles => (_queries ??= _contexts.CreateDbContext()).Set<TRole>().AsNoTracking();

    /// <inheritdoc />
    public override async Task<IdentityResult> CreateAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        context.Add(role);
        return await SaveAsync(context, role, cancellationToken);
    }

    /// <inheritdoc />
    public override async Task<IdentityResult> UpdateAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        var expectedStamp = role.ConcurrencyStamp;
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        context.Update(role);
        context.Entry(role).Property(r => r.ConcurrencyStamp).OriginalValue = expectedStamp;
        role.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        var result = await SaveAsync(context, role, cancellationToken);
        if (!result.Succeeded)
        {
            role.ConcurrencyStamp = expectedStamp;
        }

        return result;
    }

    /// <inheritdoc />
    public override async Task<IdentityResult> DeleteAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        await context.Set<TRole>().Where(r => r.Id == role.Id).ExecuteDeleteAsync(cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public override async Task<TRole?> FindByIdAsync(string roleId, CancellationToken cancellationToken)
    {
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<TRole>().AsNoTracking().FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);
    }

    /// <inheritdoc />
    public override async Task<TRole?> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
    {
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<TRole>().AsNoTracking().FirstOrDefaultAsync(r => r.NormalizedName == normalizedRoleName, cancellationToken);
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

    private async Task<IdentityResult> SaveAsync(TContext context, TRole role, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure", Description = "The role was changed by somebody else. Reload and try again." });
        }
        catch (DbUpdateException)
        {
            // The providers report a broken unique index in their own way, so look for the other role.
            await using var other = await _contexts.CreateDbContextAsync(cancellationToken);
            if (await other.Set<TRole>().AnyAsync(r => r.Id != role.Id && r.NormalizedName == role.NormalizedName, cancellationToken))
            {
                return IdentityResult.Failed(new IdentityError { Code = "DuplicateRoleName", Description = "A role with that name already exists." });
            }

            throw;
        }
    }
}
