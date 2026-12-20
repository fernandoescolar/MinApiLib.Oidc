// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

[assembly: AssemblyFixture(typeof(IdP.Tests.IdPFixture))]

namespace IdP.Tests;

/// <summary>
/// The identity provider on the database of the test project (MongoDB, PostgreSQL or a SQLite file), hosted in process. The frontend is replaced by a stub manifest, so
/// the pages render without a Vite build; the tests read the page models, not the React output.
/// </summary>
public sealed class IdPFixture : IAsyncLifetime
{
    public const string AdminUserName = "admin";
    public const string AdminPassword = "Admin-123456";

    private DockerContainer? _container;
    private readonly string _contentRoot = Path.Combine(Path.GetTempPath(), "idp-tests-" + Guid.NewGuid().ToString("N"));
    private WebApplicationFactory<Program>? _factory;

    public string Database { get; } = "idp_test_" + Guid.NewGuid().ToString("N")[..8];

    public WebApplicationFactory<Program> Factory => _factory ?? throw new InvalidOperationException("Not initialized.");

    /// <summary>The database of this test project: the same tests run on each of them.</summary>
    public static StorageProvider Storage { get; } = Enum.Parse<StorageProvider>(
        typeof(IdPFixture).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "IdPStorage").Value!);

    /// <summary>The connection string of the database, for the test that looks inside it.</summary>
    public string ConnectionString { get; private set; } = default!;

    /// <summary>The certificate of the LDAP server.</summary>
    public string LdapCertificatePath => Path.Combine(_contentRoot, "ldap.pem");

    public IIdPDatabase Db => Factory.Services.GetRequiredService<IIdPDatabase>();

    public async ValueTask InitializeAsync()
    {
        var connectionName = await StartDatabaseAsync();

        Directory.CreateDirectory(Path.Combine(_contentRoot, "wwwroot", ".vite"));
        Directory.CreateDirectory(Path.Combine(_contentRoot, "wwwroot", "assets"));
        await File.WriteAllTextAsync(Path.Combine(_contentRoot, "wwwroot", ".vite", "manifest.json"),
            """{"src/main.tsx":{"file":"assets/main.js","css":["assets/main.css"],"isEntry":true}}""");
        await File.WriteAllTextAsync(Path.Combine(_contentRoot, "wwwroot", "assets", "main.js"), "// stub");
        await File.WriteAllTextAsync(Path.Combine(_contentRoot, "wwwroot", "assets", "main.css"), "/* stub */");

        await File.WriteAllTextAsync(Path.Combine(_contentRoot, "ldap.pem"), Features.LdapAccounts.LdapTestData.CreateCertificate());

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseContentRoot(_contentRoot);
            builder.UseEnvironment("Production");
            // Settings go in the host configuration: Program reads them while it builds the application.
            foreach (var (key, value) in new Dictionary<string, string?>
            {
                ["ConnectionStrings:" + connectionName] = ConnectionString,
                ["IdP:Database"] = Database,
                ["IdP:Name"] = "Test IdP",
                ["IdP:Admin:UserName"] = AdminUserName,
                ["IdP:Admin:Password"] = AdminPassword,
                ["IdP:Admin:Email"] = "admin@example.com",
                ["IdP:Registration:Enabled"] = "true",
                ["IdP:Ldap:Enabled"] = "true",
                ["IdP:Ldap:BaseDn"] = Features.LdapAccounts.LdapTestData.BaseDn,
                ["IdP:Ldap:Address"] = "127.0.0.1",
                ["IdP:Ldap:Port"] = "0",
                ["IdP:Ldap:TlsPort"] = "0",
                ["IdP:Ldap:Certificate:Path"] = Path.Combine(_contentRoot, "ldap.pem"),
                ["IdP:Ldap:AllowUsers"] = "true",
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

        if (_container != null)
        {
            await _container.DisposeAsync();
        }

        try
        {
            Directory.Delete(_contentRoot, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    /// <summary>Starts the database and answers the name of its connection string.</summary>
    private async Task<string> StartDatabaseAsync()
    {
        switch (Storage)
        {
            case StorageProvider.MongoDB:
                var mongo = new MongoDbBuilder("mongo:8.0").Build();
                _container = mongo;
                await mongo.StartAsync();
                ConnectionString = mongo.GetConnectionString();
                return "Mongo";
            case StorageProvider.PostgreSql:
                var postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
                _container = postgres;
                await postgres.StartAsync();
                ConnectionString = postgres.GetConnectionString();
                return "Postgres";
            default:
                ConnectionString = "Data Source=data/idp.db;Pooling=False";
                return "Sqlite";
        }
    }

    /// <summary>A browser: keeps cookies, follows no redirects (the tests check them).</summary>
    public HttpClient CreateBrowser() => Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
}
