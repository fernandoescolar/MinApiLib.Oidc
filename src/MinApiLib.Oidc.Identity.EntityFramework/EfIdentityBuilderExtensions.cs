// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the Identity stores on Entity Framework Core.
/// </summary>
public static class EfIdentityBuilderExtensions
{
    /// <summary>
    /// Stores the users and roles in the database of <typeparamref name="TContext"/>, whose model has the tables of
    /// <see cref="OidcIdentityModelBuilderExtensions.ConfigureOidcIdentity{TUser, TRole}"/>. Register the context with
    /// <c>AddDbContextFactory</c>.
    /// </summary>
    /// <typeparam name="TUser">The user type.</typeparam>
    /// <typeparam name="TRole">The role type.</typeparam>
    /// <typeparam name="TContext">The context.</typeparam>
    public static IdentityBuilder AddEntityFrameworkStores<TUser, TRole, TContext>(this IdentityBuilder builder, Action<EfIdentityOptions>? configure = null)
        where TUser : OidcIdentityUser
        where TRole : OidcIdentityRole
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new EfIdentityOptions();
        configure?.Invoke(options);

        builder.Services.AddDataProtection();
        builder.Services.TryAddSingleton(options);
        builder.AddUserStore<EfUserStore<TUser, TRole, TContext>>();
        builder.Services.TryAddScoped<IRoleStore<TRole>, EfRoleStore<TRole, TContext>>();
        return builder;
    }
}
