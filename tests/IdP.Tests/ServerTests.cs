// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests;

public sealed class ServerTests(IdPFixture fixture)
{
    [Fact]
    public async Task Discovery_document_describes_the_server()
    {
        using var client = fixture.CreateBrowser();
        var discovery = await client.GetJson("/.well-known/openid-configuration");

        Assert.Equal("http://localhost", discovery.GetProperty("issuer").GetString());
        Assert.Equal("http://localhost/connect/authorize", discovery.GetProperty("authorization_endpoint").GetString());
        Assert.Equal("http://localhost/connect/token", discovery.GetProperty("token_endpoint").GetString());
        Assert.Equal("http://localhost/connect/deviceauthorization", discovery.GetProperty("device_authorization_endpoint").GetString());
        var scopes = discovery.GetProperty("scopes_supported").EnumerateArray().Select(s => s.GetString()).ToList();
        Assert.Contains("openid", scopes);
        Assert.Contains("roles", scopes);
        Assert.Contains("OidcServerApi", scopes);
        Assert.Contains("orders.read", scopes);
    }

    [Fact]
    public async Task Health_is_ok_with_the_database()
    {
        using var client = fixture.CreateBrowser();
        var response = await client.Get("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void Keeps_the_replay_cache_in_memory_without_Redis()
    {
        Assert.IsType<DefaultReplayCache>(fixture.Factory.Services.GetRequiredService<IReplayCache>());
        Assert.IsNotAssignableFrom<RedisCache>(fixture.Factory.Services.GetRequiredService<IDistributedCache>());
    }

    [Fact]
    public void Writes_refresh_tokens_and_consents_in_batches()
    {
        // The batching store is internal to MinApiLib.Oidc.Server.MongoDB.
        var store = fixture.Factory.Services.GetRequiredService<IPersistedGrantStore>();

        Assert.Equal("BatchingMongoPersistedGrantStore", store.GetType().Name);
        Assert.Contains(fixture.Factory.Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>(), service => ReferenceEquals(service, store));
    }

    [Fact]
    public void Uses_Redis_for_the_cache_and_the_replay_cache_when_Redis_is_configured()
    {
        // Nothing listens there: resolving the services does not connect. The host gets a database of its own and no
        // hosted services, so its bootstrap does not run next to the other tests.
        using var withRedis = fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:Redis", "localhost:1,abortConnect=false")
            .UseSetting("IdP:Database", "idp_redis_" + Guid.NewGuid().ToString("N")[..8])
            .ConfigureServices(services => services.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>()));

        Assert.IsType<RedisReplayCache>(withRedis.Services.GetRequiredService<IReplayCache>());
        Assert.IsAssignableFrom<RedisCache>(withRedis.Services.GetRequiredService<IDistributedCache>());
        Assert.Equal("idp:", withRedis.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<RedisCacheOptions>>().Value.InstanceName);
    }

    [Fact]
    public async Task Bootstrap_created_the_administrator_and_the_standard_configuration()
    {
        var users = fixture.Mongo.GetCollection<IdPUser>("users");
        var admin = await users.Find(u => u.UserName == IdPFixture.AdminUserName).FirstOrDefaultAsync(TestContext.Current.CancellationToken);
        Assert.NotNull(admin);
        Assert.Contains("admin", admin.Roles);
        Assert.True(admin.EmailConfirmed);

        var roles = fixture.Mongo.GetCollection<IdPRole>("roles");
        Assert.True((await roles.Find(r => r.Name == "admin").FirstAsync(TestContext.Current.CancellationToken)).BuiltIn);

        var resources = fixture.Mongo.GetCollection<MinApiLib.Oidc.Server.Core.Models.IdentityResource>("identityResources");
        var names = await resources.Find(FilterDefinition<MinApiLib.Oidc.Server.Core.Models.IdentityResource>.Empty).Project(r => r.Name).ToListAsync(TestContext.Current.CancellationToken);
        // Other tests add their own identity resources to the same database.
        Assert.Subset(names.ToHashSet(StringComparer.Ordinal), new HashSet<string>(["email", "openid", "phone", "profile", "roles"], StringComparer.Ordinal));
    }

    [Fact]
    public async Task Pages_render_the_frontend_with_their_model()
    {
        using var client = fixture.CreateBrowser();
        var response = await client.Get("/login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("login", appId);
        Assert.True(model.GetProperty("registrationEnabled").GetBoolean());
        Assert.Equal("Test IdP", model.GetProperty("product").GetProperty("name").GetString());

        var register = await client.Get("/register");
        Assert.Equal("register", (await Pages.ReadAsync(register)).AppId);

        var account = await client.Get("/account/profile");
        Assert.Equal(HttpStatusCode.Redirect, account.StatusCode);
        Assert.StartsWith("/login?returnUrl=", account.Headers.Location!.ToString(), StringComparison.Ordinal);
    }
}
