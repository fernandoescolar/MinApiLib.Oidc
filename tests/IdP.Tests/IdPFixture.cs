// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

[assembly: AssemblyFixture(typeof(IdP.Tests.IdPFixture))]

namespace IdP.Tests;

/// <summary>
/// The identity provider on a MongoDB container, hosted in process. The frontend is replaced by a stub manifest, so
/// the pages render without a Vite build; the tests read the page models, not the React output.
/// </summary>
public sealed class IdPFixture : IAsyncLifetime
{
    public const string AdminUserName = "admin";
    public const string AdminPassword = "Admin-123456";

    private readonly MongoDbContainer _container = new MongoDbBuilder("mongo:8.0").Build();
    private readonly string _contentRoot = Path.Combine(Path.GetTempPath(), "idp-tests-" + Guid.NewGuid().ToString("N"));
    private WebApplicationFactory<Program>? _factory;

    public string Database { get; } = "idp_test_" + Guid.NewGuid().ToString("N")[..8];

    public WebApplicationFactory<Program> Factory => _factory ?? throw new InvalidOperationException("Not initialized.");

    public IMongoDatabase Mongo => new MongoClient(_container.GetConnectionString()).GetDatabase(Database);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        Directory.CreateDirectory(Path.Combine(_contentRoot, "wwwroot", ".vite"));
        Directory.CreateDirectory(Path.Combine(_contentRoot, "wwwroot", "assets"));
        await File.WriteAllTextAsync(Path.Combine(_contentRoot, "wwwroot", ".vite", "manifest.json"),
            """{"src/main.tsx":{"file":"assets/main.js","css":["assets/main.css"],"isEntry":true}}""");
        await File.WriteAllTextAsync(Path.Combine(_contentRoot, "wwwroot", "assets", "main.js"), "// stub");
        await File.WriteAllTextAsync(Path.Combine(_contentRoot, "wwwroot", "assets", "main.css"), "/* stub */");

        var connectionString = _container.GetConnectionString();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseContentRoot(_contentRoot);
            builder.UseEnvironment("Production");
            // Settings go in the host configuration: Program reads them while it builds the application.
            foreach (var (key, value) in new Dictionary<string, string?>
            {
                ["ConnectionStrings:Mongo"] = connectionString,
                ["IdP:Database"] = Database,
                ["IdP:Name"] = "Test IdP",
                ["IdP:Admin:UserName"] = AdminUserName,
                ["IdP:Admin:Password"] = AdminPassword,
                ["IdP:Admin:Email"] = "admin@example.com",
                ["IdP:Registration:Enabled"] = "true",
                ["IdP:Seed:ApiScopes:0:Name"] = "orders.read",
                ["IdP:Seed:ApiScopes:0:DisplayName"] = "Read orders",
                ["Logging:LogLevel:Default"] = "Warning"
            })
            {
                builder.UseSetting(key, value);
            }
        });

        // Starts the host, and with it the bootstrap of the database.
        using var client = _factory.CreateClient();
        var health = await client.Get("/health");
        health.EnsureSuccessStatusCode();
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory != null)
        {
            await _factory.DisposeAsync();
        }

        await _container.DisposeAsync();
        try
        {
            Directory.Delete(_contentRoot, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    /// <summary>A browser: keeps cookies, follows no redirects (the tests check them).</summary>
    public HttpClient CreateBrowser() => Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
}
