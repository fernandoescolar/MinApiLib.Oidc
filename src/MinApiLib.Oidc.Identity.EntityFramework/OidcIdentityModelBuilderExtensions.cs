// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.EntityFramework;

/// <summary>
/// Adds the users and roles to a model.
/// </summary>
public static class OidcIdentityModelBuilderExtensions
{
    /// <summary>
    /// Maps the users, with their logins, passkeys and claims in tables of their own, and the roles. Call it from
    /// <c>OnModelCreating</c> of your own context, whose migrations then create the tables.
    /// </summary>
    /// <typeparam name="TUser">The user type.</typeparam>
    /// <typeparam name="TRole">The role type.</typeparam>
    /// <param name="model">The model builder.</param>
    /// <param name="tablePrefix">A prefix for the table names, for databases shared with other applications.</param>
    public static ModelBuilder ConfigureOidcIdentity<TUser, TRole>(this ModelBuilder model, string tablePrefix = "")
        where TUser : OidcIdentityUser
        where TRole : OidcIdentityRole
    {
        ArgumentNullException.ThrowIfNull(model);

        model.Entity<TUser>(user =>
        {
            user.ToTable(tablePrefix + "Users");
            user.HasKey(u => u.Id);
            user.Property(u => u.Id).HasMaxLength(64);
            user.Property(u => u.UserName).IsRequired();
            user.Property(u => u.NormalizedUserName).IsRequired();
            user.Property(u => u.ConcurrencyStamp).IsConcurrencyToken();
            user.HasIndex(u => u.NormalizedUserName).IsUnique();
            // Users without an e-mail do not collide: a NULL is different from another in a unique index.
            user.HasIndex(u => u.NormalizedEmail).IsUnique();

            user.OwnsMany(u => u.Logins, login =>
            {
                Own(login, tablePrefix + "UserLogins");
                login.HasIndex(l => new { l.LoginProvider, l.ProviderKey });
            });
            user.OwnsMany(u => u.Passkeys, passkey =>
            {
                Own(passkey, tablePrefix + "UserPasskeys");
                passkey.HasIndex(p => p.CredentialId);
            });
            user.OwnsMany(u => u.Claims, claim =>
            {
                Own(claim, tablePrefix + "UserClaims");
                claim.HasIndex(c => c.Type);
            });
            UtcConversion.Apply(user.Metadata);
        });

        model.Entity<TRole>(role =>
        {
            role.ToTable(tablePrefix + "Roles");
            role.HasKey(r => r.Id);
            role.Property(r => r.Id).HasMaxLength(64);
            role.Property(r => r.Name).IsRequired();
            role.Property(r => r.NormalizedName).IsRequired();
            role.Property(r => r.ConcurrencyStamp).IsConcurrencyToken();
            role.HasIndex(r => r.NormalizedName).IsUnique();
        });

        return model;
    }

    private static void Own<TUser, TItem>(OwnedNavigationBuilder<TUser, TItem> item, string table)
        where TUser : class
        where TItem : class
    {
        item.ToTable(table);
        item.WithOwner().HasForeignKey("UserId");
        item.Property<long>("RowId").ValueGeneratedOnAdd();
        item.HasKey("RowId");
        UtcConversion.Apply(item.OwnedEntityType);
    }
}
