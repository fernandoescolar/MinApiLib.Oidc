// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework.Tests;

public sealed class ConfigurationStoreTests(PostgreSqlFixture postgres) : IAsyncDisposable
{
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

    private static Client FullClient() => new()
    {
        ClientId = "web",
        ClientName = "Web",
        ClientSecrets = { new Secret("secret".Sha256(), "main", new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc)) },
        AllowedGrantTypes = GrantTypes.CodeAndClientCredentials,
        RequirePkce = true,
        RequireDPoP = true,
        RedirectUris = { "https://web/signin-oidc" },
        PostLogoutRedirectUris = { "https://web/signout-callback-oidc" },
        AllowedScopes = { "openid", "profile", "orders.read" },
        AllowedCorsOrigins = { "https://Web.Example.com" },
        AllowOfflineAccess = true,
        AccessTokenType = AccessTokenType.Reference,
        RefreshTokenUsage = TokenUsage.ReUse,
        RefreshTokenExpiration = TokenExpiration.Sliding,
        ConsentLifetime = 3600,
        Claims = { new ClientClaim("tenant", "contoso") },
        Properties = { ["tier"] = "gold" }
    };

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Client_round_trips_every_setting(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var client = FullClient();
        await _context.UpsertAsync(client, TestContext.Current.CancellationToken);

        var loaded = await new EfClientStore<OidcServerDbContext>(_database).FindClientByIdAsync("web");

        Assert.NotNull(loaded);
        Assert.Equivalent(client, loaded, strict: true);
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Unknown_client_is_null(DatabaseProvider provider)
    {
        await StartAsync(provider);
        Assert.Null(await new EfClientStore<OidcServerDbContext>(_database).FindClientByIdAsync("missing"));
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Resources_are_found_by_scope_and_name(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var ct = TestContext.Current.CancellationToken;
        await _context.UpsertAsync(new IdentityResources.OpenId(), ct);
        await _context.UpsertAsync(new IdentityResources.Profile(), ct);
        await _context.UpsertAsync(new ApiScope("orders.read"), ct);
        await _context.UpsertAsync(new ApiScope("orders.write"), ct);
        await _context.UpsertAsync(new ApiResource("orders") { Scopes = { "orders.read", "orders.write" }, ApiSecrets = { new Secret("api".Sha256()) } }, ct);
        await _context.UpsertAsync(new ApiResource("invoices") { Scopes = { "invoices.read" } }, ct);
        var store = new EfResourceStore<OidcServerDbContext>(_database);

        var identity = await store.FindIdentityResourcesByScopeNameAsync(["openid", "orders.read"]);
        var scopes = await store.FindApiScopesByNameAsync(["orders.read", "unknown"]);
        var byScope = await store.FindApiResourcesByScopeNameAsync(["orders.write"]);
        var byName = await store.FindApiResourcesByNameAsync(["invoices"]);
        var all = await store.GetAllResourcesAsync();

        Assert.Equal("openid", Assert.Single(identity).Name);
        Assert.Equal("orders.read", Assert.Single(scopes).Name);
        var orders = Assert.Single(byScope);
        Assert.Equal("orders", orders.Name);
        Assert.Single(orders.ApiSecrets);
        Assert.Equal("invoices", Assert.Single(byName).Name);
        Assert.Equal(2, all.IdentityResources.Count);
        Assert.Equal(2, all.ApiResources.Count);
        Assert.Equal(2, all.ApiScopes.Count);
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Identity_resource_settings_round_trip(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var profile = new IdentityResources.Profile { Required = true, Emphasize = true, Properties = { ["a"] = "b" } };
        await _context.UpsertAsync(profile, TestContext.Current.CancellationToken);

        var loaded = Assert.Single(await new EfResourceStore<OidcServerDbContext>(_database).FindIdentityResourcesByScopeNameAsync(["profile"]));

        Assert.Equivalent(profile, loaded);
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task A_client_with_the_defaults_round_trips_and_is_replaced(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var client = new Client { ClientId = "web", AllowedGrantTypes = GrantTypes.Code };

        Assert.True(await _context.UpsertAsync(client, TestContext.Current.CancellationToken));
        client.ClientName = "Renamed";
        Assert.False(await _context.UpsertAsync(client, TestContext.Current.CancellationToken));

        Assert.Equivalent(client, await new EfClientStore<OidcServerDbContext>(_database).FindClientByIdAsync("web"), strict: true);
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Cors_origins_come_from_the_clients(DatabaseProvider provider)
    {
        await StartAsync(provider);
        await _context.UpsertAsync(FullClient(), TestContext.Current.CancellationToken);
        var cors = new EfCorsPolicyService<OidcServerDbContext>(_database);

        Assert.True(await cors.IsOriginAllowedAsync("https://Web.Example.com"));
        Assert.True(await cors.IsOriginAllowedAsync("https://web.example.com"));
        Assert.False(await cors.IsOriginAllowedAsync("https://evil.example.com"));
        Assert.False(await cors.IsOriginAllowedAsync(""));
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Trusted_issuers_are_found_by_their_exact_identifier(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var issuer = new TrustedIssuer { Issuer = "https://partner.example", JwksUri = "https://partner.example/jwks", AllowedClients = { "web" }, SubjectType = TrustedIssuerSubjectType.UserName };
        await _context.UpsertAsync(issuer, TestContext.Current.CancellationToken);
        var store = new EfTrustedIssuerStore<OidcServerDbContext>(_database);

        Assert.Equivalent(issuer, await store.FindByIssuerAsync("https://partner.example", TestContext.Current.CancellationToken), strict: true);
        Assert.Null(await store.FindByIssuerAsync("https://PARTNER.example", TestContext.Current.CancellationToken));
    }
}
