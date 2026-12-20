[[go back to index]](../index.md#documentation-structure)

# Packaging and Builds

MinApiLib.Oidc consists of these NuGet packages, published on nuget.org. They target `net10.0` and `net11.0`. You can also
build them from source (see [Building from source](#building-from-source)).

## Packages

| Package | What it is for | Depends on |
|---|---|---|
| `MinApiLib.Oidc.Server` | The OpenID Connect and OAuth 2.0 server. Its endpoints are MinApiLib endpoint records and its services are registered with MinApiLib's dependency injection attribute. See [its README](../../src/MinApiLib.Oidc.Server/README.md) | `MinApiLib.Oidc.DPoP` |
| `MinApiLib.Oidc.Server.MongoDB` | MongoDB stores for the server: clients, resources, grants, device codes and signing keys. See [its README](../../src/MinApiLib.Oidc.Server.MongoDB/README.md) | `MinApiLib.Oidc.Server` |
| `MinApiLib.Oidc.Server.EntityFramework` | Entity Framework Core stores for the server, on any relational database. See [its README](../../src/MinApiLib.Oidc.Server.EntityFramework/README.md) | `MinApiLib.Oidc.Server` |
| `MinApiLib.Oidc.DPoP` | DPoP (RFC 9449) keys, proofs, thumbprints, nonces, names and proof validation, shared by the clients, the server and the APIs. See [its README](../../src/MinApiLib.Oidc.DPoP/README.md) | |
| `MinApiLib.Oidc.Http` | Access tokens for `HttpClient`, without ASP.NET Core: client credentials tokens, as bearer or DPoP-bound tokens, with caching, renewal and DPoP nonces. See [its README](../../src/MinApiLib.Oidc.Http/README.md) | `MinApiLib.Oidc.DPoP` |
| `MinApiLib.Oidc.Authentication` | The signed-in user's OpenID Connect tokens for `HttpClient` in ASP.NET Core, as bearer or DPoP-bound tokens, refreshed and kept in the session. See [its README](../../src/MinApiLib.Oidc.Authentication/README.md) | `MinApiLib.Oidc.Http` |
| `MinApiLib.Oidc.JwtBearer` | DPoP for ASP.NET Core JWT bearer authentication: `AddJwtBearer().AddDPoP()` validates the proofs of DPoP-bound tokens, rejects them as bearer tokens, issues nonces and announces both schemes. See [its README](../../src/MinApiLib.Oidc.JwtBearer/README.md) | `MinApiLib.Oidc.DPoP` |
| `MinApiLib.Scim` | SCIM 2.0 (RFC 7643, RFC 7644) server endpoints over your own user and group store: `/Users` and `/Groups` with filters, paging, sorting, `PATCH` and `.search`, and discovery. See [its README](../../src/MinApiLib.Scim/README.md) | `MinApiLib.Endpoints` |
| `MinApiLib.Scim.MongoDB` | Translates SCIM filters and sorts into MongoDB queries over your own documents. See [its README](../../src/MinApiLib.Scim.MongoDB/README.md) | `MinApiLib.Scim` |
| `MinApiLib.Scim.EntityFramework` | Translates SCIM filters and sorts into LINQ over your own entities. See [its README](../../src/MinApiLib.Scim.EntityFramework/README.md) | `MinApiLib.Scim` |
| `MinApiLib.Oidc.Identity` | ASP.NET Core Identity for the server, over any Identity store. See [its README](../../src/MinApiLib.Oidc.Identity/README.md) | `MinApiLib.Oidc.Server` |
| `MinApiLib.Oidc.Identity.MongoDB` | ASP.NET Core Identity stores on MongoDB. See [its README](../../src/MinApiLib.Oidc.Identity.MongoDB/README.md) | `MinApiLib.Oidc.Identity` |
| `MinApiLib.Oidc.Identity.EntityFramework` | ASP.NET Core Identity stores on Entity Framework Core. See [its README](../../src/MinApiLib.Oidc.Identity.EntityFramework/README.md) | `MinApiLib.Oidc.Identity` |
| `MinApiLib.Oidc.Redis` | Redis replay caches for DPoP proofs and client assertions, for several instances. See [its README](../../src/MinApiLib.Oidc.Redis/README.md) | `MinApiLib.Oidc.Server` |
| `MinApiLib.Saml` | The SAML 2.0 messages of an identity provider, without endpoints. See [its README](../../src/MinApiLib.Saml/README.md) | |
| `MinApiLib.Ldap` | A managed LDAPv3 client without native libraries. See [its README](../../src/MinApiLib.Ldap/README.md) | |
| `MinApiLib.Ldap.Server` | A read-only LDAPv3 server over your own users and groups. See [its README](../../src/MinApiLib.Ldap.Server/README.md) | `MinApiLib.Ldap` |

The main chains are `Server.MongoDB` and `Server.EntityFramework` → `Server` → `DPoP`, `Authentication` → `Http` → `DPoP`, `JwtBearer` →
`DPoP`, and `Scim.MongoDB` and `Scim.EntityFramework` → `Scim`. The SCIM packages do not depend on the OpenID Connect ones.

Which ones you need:

* **A server**: `MinApiLib.Oidc.Server`, and `MinApiLib.Oidc.Server.MongoDB` or `MinApiLib.Oidc.Server.EntityFramework` to keep
  its configuration and grants in MongoDB or in a relational database.
* **An API**: Microsoft's `AddJwtBearer` is enough for bearer tokens. Add `MinApiLib.Oidc.JwtBearer` for DPoP.
* **A worker, console or service with its own token** (client credentials): `MinApiLib.Oidc.Http`.
* **An ASP.NET Core web application that signs users in** and calls APIs with their tokens:
  `MinApiLib.Oidc.Authentication`, with the ASP.NET Core OpenID Connect handler, which it brings.
* **Requests you build yourself** (proofs, keys, thumbprints): `MinApiLib.Oidc.DPoP`.
* **Provisioning of users and groups from Entra ID, Okta or another directory** (SCIM 2.0): `MinApiLib.Scim`, and
  `MinApiLib.Scim.MongoDB` or `MinApiLib.Scim.EntityFramework` when the users are in MongoDB or in a relational database.

The client packages and `MinApiLib.Oidc.JwtBearer` work with any OpenID Connect server, not only
`MinApiLib.Oidc.Server`.

Outside these packages, the server depends on ASP.NET Core, `Microsoft.IdentityModel.*`, `MinApiLib.Endpoints` and
`MinApiLib.DependencyInjection`. It has no dependency on any IdentityServer or IdentityModel package: the protocol
constants it needs live in the `MinApiLib.Oidc.Server.Core.IdentityModel` namespace.

There is no quickstart UI and there are no `dotnet new` templates. The [samples](../../samples/README.md) show a server with its own login pages.

## Building from source

Requirements: the .NET SDK pinned in `global.json` (11.0.100 or a later feature band).

Clone the repository and build the solution:

```bash
dotnet build MinApiLib.Oidc.slnx
```

Pack the packages into a local folder:

```bash
dotnet pack MinApiLib.Oidc.slnx --configuration Release --output artifacts
```

To use them from another solution, add that folder as a package source, for example with a `nuget.config` next to
your solution:

```bash
dotnet new nugetconfig
dotnet nuget add source /path/to/MinApiLib.Oidc/artifacts --name minapilib-oidc --configfile nuget.config
```

Versions come from git tags ([MinVer](https://github.com/adamralph/minver)): a release is a tag such as `1.2.0`,
without a prefix. Any other commit builds an `-alpha.0.<height>` prerelease version, so add `--prerelease` to
`dotnet add package`.

The packages ship portable PDBs as `.snupkg` symbol packages with Source Link, XML documentation and a README.
The repository's [README](../../README.md#building) has the details of the build settings, and
[Contributing](contributing.md) how to run the tests.

[[go back to index]](../index.md#documentation-structure)
