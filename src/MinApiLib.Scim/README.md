# MinApiLib.Scim

SCIM 2.0 ([RFC 7643](https://www.rfc-editor.org/rfc/rfc7643), [RFC 7644](https://www.rfc-editor.org/rfc/rfc7644))
server endpoints for ASP.NET Core, over your own user and group store. Provisioning systems such as Microsoft Entra ID
and Okta create, update, deactivate and delete users and groups through them.

The package handles the protocol: the `/Users` and `/Groups` endpoints with filters, paging, sorting, `PATCH` and
`.search`, the discovery documents (`ServiceProviderConfig`, `ResourceTypes`, `Schemas`) and the SCIM error format.
You write two small providers that map SCIM JSON to your documents and back, and one authenticator. It is built with
[MinApiLib.Endpoints](https://github.com/fernandoescolar/MinApiLib) and targets `net10.0` and `net11.0`.
[MinApiLib.Scim.MongoDB](../MinApiLib.Scim.MongoDB/README.md) turns the filters into MongoDB queries.

## Usage

```csharp
builder.Services.AddScim(options => options.BaseUrl = _ => ValueTask.FromResult("https://login.example.com/scim/v2"))
    .AddUserProvider<MyUsers>()
    .AddGroupProvider<MyGroups>()
    .AddAuthenticator<MyTokens>();

var app = builder.Build();
app.UseRouting();
app.MapScim();
```

The endpoints are at `/scim/v2`:

| Endpoint | Verbs |
|---|---|
| `/ServiceProviderConfig`, `/ResourceTypes`, `/ResourceTypes/{id}`, `/Schemas`, `/Schemas/{id}` | `GET` |
| `/Users`, `/Groups` | `GET` (with `filter`, `startIndex`, `count`, `sortBy`, `sortOrder`, `attributes`, `excludedAttributes`), `POST` |
| `/Users/.search`, `/Groups/.search` | `POST` with the same parameters in the body |
| `/Users/{id}`, `/Groups/{id}` | `GET`, `PUT`, `PATCH`, `DELETE` |

Responses are `application/scim+json`; request bodies may be `application/scim+json` or `application/json`. Errors
are SCIM errors with `status`, `detail` and `scimType`. Bulk operations and ETags are not supported, and
`ServiceProviderConfig` says so.

## The providers

A provider implements `IScimUserProvider` or `IScimGroupProvider` (the same five methods, `IScimResourceProvider`),
registered as scoped services:

```csharp
public sealed class MyUsers(MyDbContext db) : IScimUserProvider
{
    public Task<ScimPage> SearchAsync(ScimContext context, ScimQuery query, CancellationToken ct) { ... }
    public Task<JsonObject?> GetAsync(ScimContext context, string id, ScimAttributeSelection attributes, CancellationToken ct) { ... }
    public Task<JsonObject> CreateAsync(ScimContext context, JsonObject resource, CancellationToken ct) { ... }
    public Task<JsonObject?> ReplaceAsync(ScimContext context, string id, JsonObject resource, CancellationToken ct) { ... }
    public Task<bool> DeleteAsync(ScimContext context, string id, CancellationToken ct) { ... }
}
```

- Resources are `JsonObject`s in the SCIM shape. `ScimJson` reads them case-insensitively (`GetString`,
  `GetBoolean`, which also accepts the `"True"`/`"False"` strings Entra ID sends, `PrimaryValue`, `Values`) and builds
  the shared parts (`Meta`, `Item`, `Reference`, `Timestamp`).
- `ScimContext` carries the `HttpContext` (its `User` is what the authenticator returned), the public base URL and
  the locations of resources (`context.UserLocation(id)`), for `meta.location` and `$ref`.
- `ScimQuery` has the parsed `ScimFilter`, `Skip` and `Count` (already capped), `SortBy` and `Descending`, and the
  `ScimAttributeSelection`: ask `query.Attributes.Includes("members")` before loading something expensive. The
  endpoints project the attributes of every response themselves.
- `GetAsync` returns null when there is no such resource, `ReplaceAsync` too, `DeleteAsync` returns false.
- A **PATCH** is applied by the package: it gets the resource, applies the operations to the JSON (`ScimPatch`) and
  calls `ReplaceAsync` with the result, so a provider handles one write path. The engine accepts what provisioning
  systems send: capitalized operations, a value without path with dotted or URN-prefixed keys, and
  `emails[type eq "work"].value` on an attribute without items.
  Without ETags there is no concurrency check: two PATCH requests that read the same resource at once both replace
  it, and the last one wins. Provisioning systems send one change at a time per resource; a provider that needs more
  can compare a version of its own in `ReplaceAsync`.
- Throw `ScimException` for what the store rejects: `ScimException.Conflict(...)` for a duplicate (409,
  `uniqueness`), `ScimException.InvalidValue(...)` for a bad value (400). The endpoints turn it into the response.

An attribute that is absent from a PUT is meant to be cleared, with the exceptions the provider chooses. SCIM lets a
service provider keep attributes the client did not assert, which is what you want for attributes managed on your
side (local roles, for example).

## Authentication

Provisioning systems send one static bearer token, so the usual authenticator keeps hashed tokens and looks them up:

```csharp
public sealed class MyTokens(MyDbContext db) : IScimAuthenticator
{
    public async Task<ClaimsPrincipal?> AuthenticateAsync(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
        var token = await db.FindScimTokenAsync(Hash(header["Bearer ".Length..]));
        return token == null ? null : new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "scim:" + token.Id)], "ScimToken"));
    }
}
```

Null answers `401` as a SCIM error with `WWW-Authenticate: Bearer realm="scim"`. An authenticator may also call
`HttpContext.AuthenticateAsync` with a scheme of the host, for OAuth 2.0 access tokens.

## Filters

`ScimFilter.Parse` parses the grammar of RFC 7644 section 3.4.2.2 into an AST (`ScimComparison`, `ScimLogical`,
`ScimNot`, `ScimValuePath`): `eq`, `ne`, `co`, `sw`, `ew`, `pr`, `gt`, `ge`, `lt`, `le`, `and`, `or`, `not`,
parentheses, URN-prefixed attributes and value paths such as `emails[type eq "work"]`. `ScimFilterEvaluator.Matches`
evaluates one against a JSON item, which the PATCH engine uses for filtered paths. A provider translates the AST to
its store's query language; [MinApiLib.Scim.MongoDB](../MinApiLib.Scim.MongoDB/README.md) does that for MongoDB.
`ScimPath.Parse` parses attribute paths.

## Options

| Option | Default | |
|---|---|---|
| `BaseUrl` | from the request | The public URL of the endpoints, for `meta.location` and `$ref`. Set it behind a reverse proxy |
| `MaxResults` | `200` | The most resources a list returns; announced in `ServiceProviderConfig` |
| `DefaultCount` | `100` | How many a list returns when `count` is absent |
| `DocumentationUri`, `AuthenticationDescription`, `ConfigureServiceProviderConfig` | | What `ServiceProviderConfig` says |
| `Schemas`, `ResourceTypes` | User, enterprise User, Group | What `/Schemas` and `/ResourceTypes` list. Build others with `ScimSchemas.Schema` and `ScimSchemas.Attribute` |

`MapScim()` returns an `IEndpointConventionBuilder`, so the host can add rate limiting or other conventions to every
SCIM endpoint.

The endpoints are named `Scim<Slice>`, such as `ScimGetUser`, and tagged `SCIM Users`, `SCIM Groups` and
`SCIM Discovery`, so they keep apart from the host's own endpoints in link generation and OpenAPI documents.

## Layout

The package is in layers, each in its own folder and namespace, and each uses only the ones above it in this table:

| Folder | Namespace | Contents |
|---|---|---|
| `Protocol` | `MinApiLib.Scim.Protocol` | RFC 7643 and RFC 7644 without HTTP: filters, PATCH, attribute selection, schemas, JSON helpers, constants and `ScimException` |
| `Abstractions` | `MinApiLib.Scim.Abstractions` | What the host implements or receives: the providers, the authenticator, `ScimContext`, `ScimQuery`, `ScimPage` and `ScimOptions` |
| `Http` | `MinApiLib.Scim.Http` | The endpoint pipeline, internal: the filter that authenticates every endpoint, reading bodies and writing SCIM responses |
| `Features` | `MinApiLib.Scim.Features.*` | The endpoints |
| (root) | `MinApiLib.Scim` | `AddScim`, `MapScim` and the `ScimBuilder`, which wire the rest together |

A host imports `MinApiLib.Scim`, `MinApiLib.Scim.Abstractions` and `MinApiLib.Scim.Protocol`. A test checks the
direction of the dependencies.

The endpoints are vertical slices built with MinApiLib endpoint records. Each use case has its own folder, with a
`Handler` (route, the statuses it answers, logic) and a `Request` (what it binds):

| Folder | Slices |
|---|---|
| `Features/Resources` | `ListResources`, `SearchResources`, `GetResource`, `CreateResource`, `ReplaceResource`, `PatchResource`, `DeleteResource` |
| `Features/Discovery` | `GetServiceProviderConfig`, `ListResourceTypes`, `GetResourceType`, `ListSchemas`, `GetSchema` |

`/Users` and `/Groups` are the same operations on different stores, so the resource slices are generic over the
provider and take the resource type (`ScimResource`: its name, endpoint and schema). `Features/Users` and
`Features/Groups` only register them, one line per endpoint, for `IScimUserProvider` and `IScimGroupProvider`. The
route names (`ScimGetUser`, `ScimListGroups`...) and OpenAPI tags come from the resource type.

Some API conventions do not apply to a protocol: the bodies are SCIM JSON documents, so there is no response type
per slice, and the ids belong to the provider. Bodies are read in the handler instead of bound with `[FromBody]`, and
input is checked by the protocol code instead of a validator, so that every error is a SCIM error.
