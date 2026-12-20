// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// What the Identity role stores of the packages share.
/// </summary>
/// <typeparam name="TRole">The role type.</typeparam>
public abstract class OidcRoleStoreBase<TRole> : IQueryableRoleStore<TRole>
    where TRole : OidcIdentityRole
{
    /// <summary>
    /// The roles, for LINQ queries through <see cref="RoleManager{TRole}.Roles"/>.
    /// </summary>
    public abstract IQueryable<TRole> Roles { get; }

    /// <inheritdoc />
    public abstract Task<IdentityResult> CreateAsync(TRole role, CancellationToken cancellationToken);

    /// <inheritdoc />
    public abstract Task<IdentityResult> UpdateAsync(TRole role, CancellationToken cancellationToken);

    /// <inheritdoc />
    public abstract Task<IdentityResult> DeleteAsync(TRole role, CancellationToken cancellationToken);

    /// <inheritdoc />
    public virtual Task<string> GetRoleIdAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        return Task.FromResult(role.Id);
    }

    /// <inheritdoc />
    public virtual Task<string?> GetRoleNameAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        return Task.FromResult<string?>(role.Name);
    }

    /// <inheritdoc />
    public virtual Task SetRoleNameAsync(TRole role, string? roleName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        role.Name = roleName ?? throw new ArgumentNullException(nameof(roleName));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<string?> GetNormalizedRoleNameAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        return Task.FromResult<string?>(role.NormalizedName);
    }

    /// <inheritdoc />
    public virtual Task SetNormalizedRoleNameAsync(TRole role, string? normalizedName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        role.NormalizedName = normalizedName ?? throw new ArgumentNullException(nameof(normalizedName));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public abstract Task<TRole?> FindByIdAsync(string roleId, CancellationToken cancellationToken);

    /// <inheritdoc />
    public abstract Task<TRole?> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken);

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
