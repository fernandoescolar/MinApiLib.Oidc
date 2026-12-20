// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework.Tests;

/// <summary>
/// A server that keeps everything in the database: the client and API come from the database, the reference token is a
/// persisted grant and the signing key is created by automatic key management in the database.
/// </summary>
public sealed class ServerEndToEndTests(PostgreSqlFixture postgres) : IAsyncDisposable
{
    private TestDatabase<OidcServerDbContext> _database = default!;
    private IHost? _host;

    public async ValueTask DisposeAsync()
    {
        if (_host != null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        await _database.DisposeAsync();
    }

    private async Task<HttpClient> StartAsync(DatabaseProvider provider)
    {
        _database = await postgres.CreateAsync<OidcServerDbContext>(provider);
        await using var context = _database.CreateDbContext();
        var ct = TestContext.Current.CancellationToken;
        await context.UpsertAsync(new Client
        {
            ClientId = "worker",
            ClientSecrets = { new Secret("secret".Sha256()) },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AccessTokenType = AccessTokenType.Reference,
            AllowedScopes = { "orders.read" }
        }, ct);
        await context.UpsertAsync(new ApiScope("orders.read"), ct);
        await context.UpsertAsync(new ApiResource("orders") { Scopes = { "orders.read" }, ApiSecrets = { new Secret("api-secret".Sha256()) } }, ct);

        _host = await new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services => services
                    .AddSingleton<IDbContextFactory<OidcServerDbContext>>(_database)
                    .AddOidcServer(options => options.KeyManagement.Enabled = true)
                    .AddEntityFrameworkStores<OidcServerDbContext>())
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseOidcServer();
                    app.UseEndpoints(endpoints => endpoints.MapOidcServer());
                }))
            .StartAsync(ct);

        return _host.GetTestClient();
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Tokens_grants_and_keys_live_in_the_database(DatabaseProvider provider)
    {
        var http = await StartAsync(provider);
        var ct = TestContext.Current.CancellationToken;

        using var tokenRequest = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = "worker",
            ["client_secret"] = "secret",
            ["scope"] = "orders.read"
        });
        var tokenResponse = await http.PostAsync("https://server/connect/token", tokenRequest, ct);
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
        var accessToken = JsonElement.Parse(await tokenResponse.Content.ReadAsStringAsync(ct)).GetProperty("access_token").GetString()!;

        using var introspection = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["token"] = accessToken,
            ["client_id"] = "orders",
            ["client_secret"] = "api-secret"
        });
        var introspectionResponse = await http.PostAsync("https://server/connect/introspect", introspection, ct);
        var result = JsonElement.Parse(await introspectionResponse.Content.ReadAsStringAsync(ct));
        Assert.True(result.GetProperty("active").GetBoolean());
        Assert.Equal("worker", result.GetProperty("client_id").GetString());

        var jwks = JsonElement.Parse(await http.GetStringAsync("https://server/.well-known/openid-configuration/jwks", ct));
        Assert.NotEmpty(jwks.GetProperty("keys").EnumerateArray());

        await using var context = _database.CreateDbContext();
        var grant = await context.Set<PersistedGrantEntity>().SingleAsync(g => g.ClientId == "worker", ct);
        Assert.Equal(OidcServerConstants.PersistedGrantTypes.ReferenceToken, grant.Type);
        Assert.NotNull(grant.Expiration);
        Assert.True(await context.Set<SigningKeyEntity>().AnyAsync(ct));
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Unknown_client_in_the_database_is_rejected(DatabaseProvider provider)
    {
        var http = await StartAsync(provider);

        using var tokenRequest = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = "nobody",
            ["client_secret"] = "secret"
        });
        var response = await http.PostAsync("https://server/connect/token", tokenRequest, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("invalid_client", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }
}
