// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB.Tests;

/// <summary>
/// ASP.NET Core Identity on the MongoDB stores, over a database of its own, with the managers of one scope.
/// </summary>
public sealed class IdentityHost<TUser> : IAsyncDisposable
    where TUser : MongoIdentityUser
{
    private readonly ServiceProvider _provider;
    private readonly AsyncServiceScope _scope;

    public IdentityHost(MongoFixture mongo, Action<MongoIdentityOptions>? configure = null)
    {
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton(mongo.Client);
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddIdentityCore<TUser>(options => options.Lockout.MaxFailedAccessAttempts = 2)
            .AddRoles<MongoIdentityRole>()
            .AddMongoStores<TUser, MongoIdentityRole>(options =>
            {
                options.DatabaseName = "test_" + Guid.NewGuid().ToString("N");
                configure?.Invoke(options);
            })
            .AddDefaultTokenProviders();
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        _scope = _provider.CreateAsyncScope();
    }

    public IServiceProvider Services => _scope.ServiceProvider;

    public UserManager<TUser> Users => Services.GetRequiredService<UserManager<TUser>>();

    public RoleManager<MongoIdentityRole> Roles => Services.GetRequiredService<RoleManager<MongoIdentityRole>>();

    public MongoIdentityCollections<TUser, MongoIdentityRole> Collections => Services.GetRequiredService<MongoIdentityCollections<TUser, MongoIdentityRole>>();

    /// <summary>
    /// Runs the hosted services, which create the indexes.
    /// </summary>
    public async Task StartAsync()
    {
        foreach (var service in _provider.GetServices<IHostedService>())
        {
            await service.StartAsync(TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// The user document as stored.
    /// </summary>
    public Task<BsonDocument> RawAsync(string id)
        => Collections.Users.Database.GetCollection<BsonDocument>(Collections.Users.CollectionNamespace.CollectionName)
            .Find(new BsonDocument("_id", id)).SingleAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }
}
