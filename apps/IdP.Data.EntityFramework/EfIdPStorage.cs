// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>Everything in one relational database, whose tables are created and updated by migrations at startup.</summary>
public abstract class EfIdPStorage(EfStorageOptions options) : IdPStorage
{
    protected EfStorageOptions Options { get; } = options;

    public override void AddDatabase(IServiceCollection services)
    {
        services.AddSingleton(Options);
        AddContext(services);
        services.AddSingleton<IIdPDatabase, EfIdPDatabase>();
        services.AddSingleton<IScimDirectory, EfScimDirectory>();
        services.AddSingleton<IXmlRepository, EfXmlRepository>();
        services.AddHostedService<EventRetention>();
    }

    public override void AddServerStores(IOidcServerBuilder builder) => builder.AddEntityFrameworkStores<IdPDbContext>();

    public override void AddIdentityStores(IdentityBuilder builder)
        => builder.AddEntityFrameworkStores<IdPUser, IdPRole, IdPDbContext>(stores => stores.AuthenticatorKeyProtectionPurpose = AuthenticatorKeyPurpose);

    /// <summary>Registers the factory of the context of the provider.</summary>
    protected abstract void AddContext(IServiceCollection services);

    protected static void AddContext<TContext>(IServiceCollection services, Action<IServiceProvider, DbContextOptionsBuilder> configure)
        where TContext : IdPDbContext
    {
        services.AddDbContextFactory<TContext>(configure);
        services.AddSingleton<IDbContextFactory<IdPDbContext>, IdPDbContextFactory<TContext>>();
    }
}
