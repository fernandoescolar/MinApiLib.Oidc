# MinApiLib.Oidc.Server.EntityFramework

Entity Framework Core stores for [MinApiLib.Oidc.Server](../MinApiLib.Oidc.Server/README.md), on any relational
database EF Core supports. One call keeps all of this in the database of a context of yours:

- **Configuration:** clients, identity resources, API resources, API scopes, trusted issuers, and the CORS origins of
  the clients.
- **Operational data:** persisted grants (authorization codes, refresh and reference tokens, consents, pushed
  authorization requests, nonces) and device codes.
- **Signing keys** of automatic key management, shared by every server instance that uses the database.

It targets `net10.0` (EF Core 10) and `net11.0` (EF Core 11), and is tested on SQLite and PostgreSQL.

## Usage

Add the provider of your database and register the context with a **factory**: the stores create a short-lived context
for each operation.

```csharp
builder.Services.AddDbContextFactory<OidcServerDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddOidcServer(options => options.KeyManagement.Enabled = true)
    .AddEntityFrameworkStores<OidcServerDbContext>();
```

`OidcServerDbContext` has only the tables of the server. To keep them next to your own, map them in your context:

```csharp
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ConfigureOidcServer(tablePrefix: "Oidc");
}
```

The package has **no migrations**, because they depend on the database: create them in your project with
`dotnet ef migrations add`, and apply them as you do with your own tables.

| Option | Default | |
|---|---|---|
| `UseForConfiguration` | `true` | Clients, resources, trusted issuers and CORS origins |
| `UseForOperationalData` | `true` | Persisted grants and device codes |
| `UseForSigningKeys` | `true` | Keys of automatic key management (`KeyManagement.Enabled`) |
| `CleanupInterval` | 15 minutes | How often expired grants and device codes are deleted. `TimeSpan.Zero` never deletes them. The server rejects expired entries until then |

Trusted issuers are read only when `OidcServerOptions.JwtBearerGrant.Enabled` is set.

## Tables

| Table | Key | Contents |
|---|---|---|
| `Clients`, `IdentityResources`, `ApiResources`, `ApiScopes`, `TrustedIssuers` | Client id, name or issuer | A few columns to search by, and the whole model as JSON in `Data`, so a new property of a model needs no migration |
| `PersistedGrants` | Grant key | The grant's metadata and its serialized data |
| `DeviceCodes` | Device code | User code, subject, client, expiration and the serialized `DeviceCode` |
| `SigningKeys` | Key id | The serialized key, protected with ASP.NET Core Data Protection by default |

## Managing the configuration

`UpsertAsync` creates or replaces a client, a resource, a scope or a trusted issuer, for seeding or for an
administration tool, and answers whether it was created:

```csharp
await using var context = await contexts.CreateDbContextAsync();
await context.UpsertAsync(new ApiScope("orders.read"));
```

## Tests

`tests/MinApiLib.Oidc.Server.EntityFramework.Tests` runs the stores and a server end to end on SQLite files and on a
PostgreSQL that [Testcontainers](https://dotnet.testcontainers.org/) starts in Docker.

## License

Apache License 2.0, like MinApiLib.Oidc.Server. The repository's [NOTICE](../../NOTICE) holds the attribution.
