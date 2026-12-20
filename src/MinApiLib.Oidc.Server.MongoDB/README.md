# MinApiLib.Oidc.Server.MongoDB

MongoDB stores for [MinApiLib.Oidc.Server](../MinApiLib.Oidc.Server/README.md). One call keeps all of this in
MongoDB:

- **Configuration:** clients, identity resources, API resources, API scopes, and the CORS origins of the clients.
- **Operational data:** persisted grants (authorization codes, refresh and reference tokens, consents, pushed
  authorization requests, nonces) and device codes.
- **Signing keys** of automatic key management, shared by every server instance that uses the database.

It uses the official [MongoDB C# driver](https://www.mongodb.com/docs/drivers/csharp/) (Apache-2.0) and targets
`net10.0` and `net11.0`.

## Usage

```csharp
builder.Services.AddOidcServer(options => options.KeyManagement.Enabled = true)
    .AddMongoStores(options =>
    {
        options.ConnectionString = builder.Configuration.GetConnectionString("Mongo");
        options.DatabaseName = "login";
    });
```

| Option | Default | |
|---|---|---|
| `ConnectionString` | | Leave it empty to use an `IMongoClient` registered by the host |
| `DatabaseName` | `oidcserver` | |
| `CollectionPrefix` | empty | For databases shared with other applications |
| `UseForConfiguration` | `true` | Clients, resources and CORS origins |
| `UseForOperationalData` | `true` | Persisted grants and device codes |
| `UseForSigningKeys` | `true` | Keys of automatic key management (`KeyManagement.Enabled`) |
| `CreateIndexes` | `true` | Creates the indexes when the host starts |
| `GrantWriteBatching` | off | Writes persisted grants in batches: see [Batched grant writes](#batched-grant-writes) |

Turn off a group to keep it elsewhere: for example, `UseForConfiguration = false` with `AddInMemoryClients(...)`
keeps the clients in code and only the grants in MongoDB. The registered stores are the usual ones, so
`AddClientStoreCache<MongoClientStore>()` and the other caching helpers work on top of them.

## Collections

| Collection | Document id | Contents |
|---|---|---|
| `clients` | `ClientId` | `Client`, as is |
| `identityResources`, `apiResources`, `apiScopes` | `Name` | `IdentityResource`, `ApiResource`, `ApiScope`, as is |
| `persistedGrants` | grant key | `PersistedGrantDocument`: the grant's metadata and its serialized data |
| `deviceCodes` | device code | `DeviceFlowDocument`: user code, subject, client, expiration and the serialized `DeviceCode` |
| `signingKeys` | key id | `SigningKeyDocument`: the serialized key, protected with ASP.NET Core Data Protection by default |

Enums are stored as strings, and unknown fields are ignored, so documents written by a newer version still load.

`persistedGrants` and `deviceCodes` have a TTL index on `Expiration`: MongoDB deletes expired documents, so the
server needs no clean-up job. MongoDB checks TTL indexes about once a minute; until then the server rejects the
expired entries itself.

## Batched grant writes

Each sign-in and each token refresh stores a grant. Under load, that is one MongoDB round trip per request. With
`GrantWriteBatching`, the store groups those writes and sends one bulk write per batch:

```csharp
.AddMongoStores(options =>
{
    options.GrantWriteBatching.Enabled = true;
    options.GrantWriteBatching.MaxDelay = TimeSpan.FromMilliseconds(500); // default: 1 second
    options.GrantWriteBatching.MaxBatchSize = 200;                       // default: 100
});
```

A batch is written when it is full or when `MaxDelay` has passed, whichever comes first, and batches are written one
at a time, in order. The buffer is built with [System.Reactive](https://github.com/dotnet/reactive) (MIT).

What it changes:

- **Other instances see a batched grant later.** The instance that stored it reads it from memory until its batch is
  written; the others don't find it until then, at most `MaxDelay` later. That is why only `refresh_token` and
  `user_consent` are batched by default (`GrantTypes`): they are read again minutes later. An authorization code or
  a reference token is usually read at once by whichever instance gets the next request, so add them only with
  sticky sessions or a single instance.
- **A used refresh token is marked as consumed with the same delay**, so with `OneTimeOnly` refresh tokens another
  instance may accept it again during that window.
- **Removing grants is never batched.** A grant removed while its batch waits is not written afterwards.
- **A failed batch is logged and dropped.** The request that stored the grant has already answered, so the user
  will have to sign in again when that refresh token is used.
- **The queued batches are written when the host stops**, within its shutdown timeout. A process that is killed
  loses them.

## Managing the configuration

`OidcServerMongoContext` exposes the collections and upserts, for seeding or for an administration tool:

```csharp
var context = app.Services.GetRequiredService<OidcServerMongoContext>();

await context.UpsertAsync(new Client
{
    ClientId = "web",
    ClientSecrets = { new Secret("secret".Sha256()) },
    AllowedGrantTypes = GrantTypes.Code,
    RedirectUris = { "https://web.example.com/signin-oidc" },
    AllowedScopes = { "openid", "profile", "orders.read" }
});
await context.UpsertAsync(new ApiScope("orders.read"));
await context.UpsertAsync(new ApiResource("orders") { Scopes = { "orders.read" } });
```

The [sample server](../../samples/README.md) seeds its configuration this way when it runs with MongoDB.

## Tests

`tests/MinApiLib.Oidc.Server.MongoDB.Tests` runs the stores and a server end to end against a real MongoDB, which
[Testcontainers](https://dotnet.testcontainers.org/) starts in Docker (`mongo:8.0`). Running them needs Docker.

## License

Apache License 2.0, like MinApiLib.Oidc.Server. The repository's [NOTICE](../../NOTICE) holds the attribution.
