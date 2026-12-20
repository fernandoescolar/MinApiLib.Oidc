// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.EntityFramework.Tests;

/// <summary>
/// Identity on an empty database: the user and role managers an application would use.
/// </summary>
public sealed class IdentityHost : IAsyncDisposable
{
    private readonly ServiceProvider _provider;
    private readonly AsyncServiceScope _scope;

    private IdentityHost(TestDatabase<TestIdentityContext> database)
    {
        Database = database;
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<IDbContextFactory<TestIdentityContext>>(database);
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddIdentityCore<TestUser>(options => options.Lockout.MaxFailedAccessAttempts = 2)
            .AddRoles<OidcIdentityRole>()
            .AddEntityFrameworkStores<TestUser, OidcIdentityRole, TestIdentityContext>()
            .AddDefaultTokenProviders();
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        _scope = _provider.CreateAsyncScope();
    }

    public static async Task<IdentityHost> CreateAsync(DatabaseProvider provider, PostgreSqlFixture postgres)
        => new(await postgres.CreateAsync<TestIdentityContext>(provider));

    public TestDatabase<TestIdentityContext> Database { get; }

    public UserManager<TestUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();

    public RoleManager<OidcIdentityRole> Roles => _scope.ServiceProvider.GetRequiredService<RoleManager<OidcIdentityRole>>();

    /// <summary>
    /// The user as stored.
    /// </summary>
    public async Task<TestUser> RawAsync(string id)
    {
        await using var context = Database.CreateDbContext();
        return await context.Set<TestUser>().AsNoTracking().AsSplitQuery().SingleAsync(u => u.Id == id, TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
        await Database.DisposeAsync();
    }
}
