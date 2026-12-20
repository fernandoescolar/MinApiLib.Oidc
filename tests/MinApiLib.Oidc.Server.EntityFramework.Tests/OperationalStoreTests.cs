// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework.Tests;

public sealed class OperationalStoreTests(PostgreSqlFixture postgres) : IAsyncDisposable
{
    private static readonly DateTime Now = new(2027, 1, 15, 8, 0, 0, DateTimeKind.Utc);

    private TestDatabase<OidcServerDbContext> _database = default!;
    private OidcServerDbContext _context = default!;

    private async Task StartAsync(DatabaseProvider provider)
    {
        _database = await postgres.CreateAsync<OidcServerDbContext>(provider);
        _context = _database.CreateDbContext();
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
        await _database.DisposeAsync();
    }

    private static PersistedGrant Grant(string key, string subject = "bob", string client = "web", string type = "refresh_token", string? session = "s1") => new()
    {
        Key = key,
        Type = type,
        SubjectId = subject,
        SessionId = session,
        ClientId = client,
        Description = "laptop",
        CreationTime = Now,
        Expiration = Now.AddHours(1),
        Data = "{\"value\":1}"
    };

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Grant_round_trips_and_is_replaced_on_store(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var store = new EfPersistedGrantStore<OidcServerDbContext>(_database);
        var grant = Grant("k1");

        await store.StoreAsync(grant);
        grant.ConsumedTime = Now.AddMinutes(5);
        await store.StoreAsync(grant);

        Assert.Equivalent(grant, await store.GetAsync("k1"), strict: true);
        Assert.Equal(1, await _context.Set<PersistedGrantEntity>().CountAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Grants_are_filtered_and_removed(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var store = new EfPersistedGrantStore<OidcServerDbContext>(_database);
        await store.StoreAsync(Grant("a"));
        await store.StoreAsync(Grant("b", type: "reference_token"));
        await store.StoreAsync(Grant("c", client: "spa"));
        await store.StoreAsync(Grant("d", subject: "alice", session: "s2"));

        Assert.Equal(3, (await store.GetAllAsync(new PersistedGrantFilter { SubjectId = "bob" })).Count());
        Assert.Equal(["a"], (await store.GetAllAsync(new PersistedGrantFilter { SubjectId = "bob", ClientId = "web", Type = "refresh_token" })).Select(g => g.Key));
        Assert.Equal(["d"], (await store.GetAllAsync(new PersistedGrantFilter { SessionId = "s2" })).Select(g => g.Key));

        await store.RemoveAllAsync(new PersistedGrantFilter { SubjectId = "bob", ClientId = "web" });
        await store.RemoveAsync("d");

        Assert.Null(await store.GetAsync("a"));
        Assert.Null(await store.GetAsync("b"));
        Assert.NotNull(await store.GetAsync("c"));
        Assert.Null(await store.GetAsync("d"));
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Grant_filter_needs_a_value(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var store = new EfPersistedGrantStore<OidcServerDbContext>(_database);

        await Assert.ThrowsAsync<ArgumentException>(() => store.GetAllAsync(new PersistedGrantFilter()));
        await Assert.ThrowsAsync<ArgumentException>(() => store.RemoveAllAsync(new PersistedGrantFilter()));
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Device_codes_round_trip_with_their_subject(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var store = new EfDeviceFlowStore<OidcServerDbContext>(_database, new PersistentGrantSerializer());
        var code = new DeviceCode
        {
            ClientId = "tv",
            CreationTime = Now,
            Lifetime = 300,
            RequestedScopes = ["openid", "orders.read"],
            IsOpenId = true
        };

        await store.StoreDeviceAuthorizationAsync("device-1", "123456", code);
        Assert.Equal("tv", (await store.FindByUserCodeAsync("123456"))?.ClientId);
        Assert.False((await store.FindByDeviceCodeAsync("device-1"))!.IsAuthorized);

        code.IsAuthorized = true;
        code.Subject = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "bob"), new Claim("name", "Bob")], "pwd"));
        code.AuthorizedScopes = ["openid"];
        code.SessionId = "s1";
        await store.UpdateByUserCodeAsync("123456", code);

        var authorized = await store.FindByDeviceCodeAsync("device-1");
        Assert.True(authorized!.IsAuthorized);
        Assert.Equal("bob", authorized.Subject!.FindFirst("sub")!.Value);
        var row = await _context.Set<DeviceFlowEntity>().SingleAsync(d => d.Id == "device-1", TestContext.Current.CancellationToken);
        Assert.Equal("bob", row.SubjectId);
        Assert.Equal(Now.AddSeconds(300), row.Expiration);

        await store.RemoveByDeviceCodeAsync("device-1");
        Assert.Null(await store.FindByUserCodeAsync("123456"));
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Signing_keys_are_stored_loaded_and_deleted(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var store = new EfSigningKeyStore<OidcServerDbContext>(_database);
        var key = new SerializedKey { Id = "k1", Version = 1, Created = Now, Algorithm = "RS256", Data = "protected", DataProtected = true };

        await store.StoreKeyAsync(key);
        Assert.Equivalent(key, Assert.Single(await store.LoadKeysAsync()), strict: true);

        key.Retired = Now.AddHours(1);
        await store.StoreKeyAsync(key);
        Assert.Equivalent(key, Assert.Single(await store.LoadKeysAsync()), strict: true);

        await store.DeleteKeyAsync("k1");
        Assert.Empty(await store.LoadKeysAsync());
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task A_grant_stored_by_several_requests_at_once_is_stored_once(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var store = new EfPersistedGrantStore<OidcServerDbContext>(_database);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => store.StoreAsync(Grant("same")), TestContext.Current.CancellationToken)));

        Assert.Equal(1, await _context.Set<PersistedGrantEntity>().CountAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task The_cleanup_deletes_what_expired_and_nothing_else(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var grants = new EfPersistedGrantStore<OidcServerDbContext>(_database);
        var expired = Grant("expired");
        expired.Expiration = DateTime.UtcNow.AddMinutes(-1);
        var eternal = Grant("eternal");
        eternal.Expiration = null;
        var live = Grant("live");
        live.Expiration = DateTime.UtcNow.AddMinutes(5);
        foreach (var grant in new[] { expired, eternal, live })
        {
            await grants.StoreAsync(grant);
        }

        var devices = new EfDeviceFlowStore<OidcServerDbContext>(_database, new PersistentGrantSerializer());
        await devices.StoreDeviceAuthorizationAsync("old", "1", new DeviceCode { ClientId = "tv", CreationTime = DateTime.UtcNow.AddHours(-1), Lifetime = 60 });
        await devices.StoreDeviceAuthorizationAsync("new", "2", new DeviceCode { ClientId = "tv", CreationTime = DateTime.UtcNow, Lifetime = 60 });
        using var cleanup = new ExpiredGrantCleanup<OidcServerDbContext>(_database, new EfStoreOptions(), TimeProvider.System, NullLogger<ExpiredGrantCleanup<OidcServerDbContext>>.Instance);

        Assert.Equal(2, await cleanup.CleanAsync(TestContext.Current.CancellationToken));

        Assert.Null(await grants.GetAsync("expired"));
        Assert.NotNull(await grants.GetAsync("eternal"));
        Assert.NotNull(await grants.GetAsync("live"));
        Assert.Null(await devices.FindByDeviceCodeAsync("old"));
        Assert.NotNull(await devices.FindByDeviceCodeAsync("new"));
    }
}
