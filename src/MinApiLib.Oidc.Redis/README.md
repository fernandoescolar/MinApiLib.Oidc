# MinApiLib.Oidc.Redis

Redis replay caches for [MinApiLib.Oidc.Server](../MinApiLib.Oidc.Server/README.md) and
[MinApiLib.Oidc.JwtBearer](../MinApiLib.Oidc.JwtBearer/README.md). With them, a DPoP proof or a client assertion
(`private_key_jwt`) is accepted once even when several instances get it at the same moment.

The default caches use `IDistributedCache`, which can read and write but cannot "add if missing" in one step. Two
instances may both read "not seen" before either writes. These caches record each handle with a single Redis
command, `SET key 1 PX <lifetime> NX`. Redis runs commands one at a time, so only one instance sets the key; the
others get a replay.

It targets `net10.0` and `net11.0` and uses
[Microsoft.Extensions.Caching.StackExchangeRedis](https://www.nuget.org/packages/Microsoft.Extensions.Caching.StackExchangeRedis).

## Usage

Register the Redis distributed cache, then the replay cache. The server:

```csharp
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "login:";
});

builder.Services.AddOidcServer()
    .AddRedisReplayCache();
```

An API that accepts DPoP-bound tokens:

```csharp
builder.Services.AddStackExchangeRedisCache(options =>
    options.Configuration = builder.Configuration.GetConnectionString("Redis"));
builder.Services.AddRedisDPoPReplayCache();

builder.Services.AddAuthentication()
    .AddJwtBearer(options => { /* ... */ })
    .AddDPoP();
```

| Method | Replaces | Remembers |
|---|---|---|
| `AddRedisReplayCache()` | `DefaultReplayCache` (`IReplayCache`) | DPoP proofs and client assertions accepted by the server |
| `AddRedisDPoPReplayCache()` | `InMemoryDPoPReplayCache` (`IDPoPReplayCache`) | DPoP proofs accepted by the API |

## One connection

The replay caches do not open a connection of their own. They use the distributed cache's connection.
`RedisCache` does not expose that connection, but it opens it through `RedisCacheOptions.ConnectionMultiplexerFactory`.
The package wraps that factory so every call returns the same connection:

- with `Configuration` or `ConfigurationOptions`, it opens the connection once and the cache and the replay caches
  share it;
- with your own `ConnectionMultiplexerFactory`, it calls it once and shares what it returns;
- if the connection fails, the next call tries again, as `RedisCache` does.

## Keys

Each handle is a string key that expires with the handle. Keys start with the cache's `InstanceName`:

| Cache | Key |
|---|---|
| Server | `{InstanceName}MinApiLib.Oidc.Server.Replay:{purpose}{handle}` |
| API | `{InstanceName}MinApiLib.Oidc.JwtBearer.Replay:{thumbprint and jti}` |

A handle that has already expired is not stored, because it would be rejected anyway.
