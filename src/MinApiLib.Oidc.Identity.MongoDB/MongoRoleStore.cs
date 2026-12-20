// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// The ASP.NET Core Identity role store on MongoDB, for the <see cref="RoleManager{TRole}"/>.
/// </summary>
/// <remarks>
/// Renaming a role does not rename it in the users, which keep role names: a derived store can override
/// <see cref="UpdateAsync"/> to do it.
/// </remarks>
/// <typeparam name="TRole">The role type.</typeparam>
public class MongoRoleStore<TRole> : OidcRoleStoreBase<TRole>
    where TRole : OidcIdentityRole
{
    private readonly IMongoCollection<TRole> _roles;

    /// <summary>
    /// Initializes a new instance of the <see cref="MongoRoleStore{TRole}"/> class.
    /// </summary>
    public MongoRoleStore(IMongoCollection<TRole> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);
        _roles = roles;
    }

    /// <summary>
    /// The roles, for LINQ queries through <see cref="RoleManager{TRole}.Roles"/>.
    /// </summary>
    public override IQueryable<TRole> Roles => _roles.AsQueryable();

    /// <inheritdoc />
    public override async Task<IdentityResult> CreateAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        try
        {
            await _roles.InsertOneAsync(role, cancellationToken: cancellationToken).ConfigureAwait(false);
            return IdentityResult.Success;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return IdentityResult.Failed(new IdentityError { Code = "DuplicateRoleName", Description = "A role with that name already exists." });
        }
    }

    /// <inheritdoc />
    public override async Task<IdentityResult> UpdateAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        var expectedStamp = role.ConcurrencyStamp;
        role.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        try
        {
            var result = await _roles.ReplaceOneAsync(r => r.Id == role.Id && r.ConcurrencyStamp == expectedStamp, role, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (result.MatchedCount == 0)
            {
                role.ConcurrencyStamp = expectedStamp;
                return IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure", Description = "The role was changed by somebody else. Reload and try again." });
            }

            return IdentityResult.Success;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            role.ConcurrencyStamp = expectedStamp;
            return IdentityResult.Failed(new IdentityError { Code = "DuplicateRoleName", Description = "A role with that name already exists." });
        }
    }

    /// <inheritdoc />
    public override async Task<IdentityResult> DeleteAsync(TRole role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        await _roles.DeleteOneAsync(r => r.Id == role.Id, cancellationToken).ConfigureAwait(false);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public override Task<TRole?> FindByIdAsync(string roleId, CancellationToken cancellationToken)
        => _roles.Find(r => r.Id == roleId).FirstOrDefaultAsync(cancellationToken)!;

    /// <inheritdoc />
    public override Task<TRole?> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
        => _roles.Find(r => r.NormalizedName == normalizedRoleName).FirstOrDefaultAsync(cancellationToken)!;
}
