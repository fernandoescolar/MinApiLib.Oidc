# Changelog

This file summarises how MinApiLib.Oidc differs from
[IdentityServer4 4.1.2](https://github.com/IdentityServer/IdentityServer4/tree/4.1.2), the last upstream release, from
which parts of `MinApiLib.Oidc.Server` derive. The `archived/identity-server` branch keeps the intermediate
IdentityServer packages, where many of the protocol changes below were first made. The list is
cumulative: it also has the changes that were already in 1.0.0.

## [2.0.0] - 2026-12-20

### Applications

- **`apps/IdP`.** A complete identity provider built on the packages, in the style of Keycloak, published as the
  Docker image `ghcr.io/fernandoescolar/minapilib-oidc-idp`: users with ASP.NET Core Identity (passwords,
  lockout, e-mail verification, authenticator apps with recovery codes, passkeys, external logins), sign-in through
  external OpenID Connect providers configured at run time, self-registration, forgotten password, consent and device
  verification pages, an account console, an administration console and a JSON administration API (clients,
  resources, users, roles, groups, identity providers, sessions and tokens, signing keys, audit events). The pages are
  React + TypeScript + Tailwind. See [its README](apps/IdP/README.md).
- **SCIM 2.0 provisioning in `apps/IdP`.** `/scim/v2` for Microsoft Entra ID, Okta and other provisioning systems,
  built on `MinApiLib.Scim`. Provisioning systems authenticate with SCIM tokens, created
  and revoked in the administration console and stored hashed; the provisioned attributes become claims of the user.
- **Redis in `apps/IdP`.** With `ConnectionStrings__Redis`, the IdP keeps its distributed cache in Redis and uses
  `MinApiLib.Oidc.Redis` for the replay cache, so several instances accept each DPoP proof and client assertion once.
  The Aspire AppHost (`apps/apphost.cs`) starts a Redis container for it.
- **Batched grant writes in `apps/IdP`.** The IdP turns on `GrantWriteBatching` of `MinApiLib.Oidc.Server.MongoDB`:
  refresh tokens and consents go to MongoDB in bulk writes, at most a second later.
- **`apps/IdP` on the Identity packages.** Its users and roles derive from `OidcIdentityUser` and
  `OidcIdentityRole`, and its Identity store, profile service and session check come from
  `MinApiLib.Oidc.Identity.MongoDB` and `MinApiLib.Oidc.Identity`. The documents in MongoDB keep their shape, and the
  TOTP secrets and recovery codes stored before still work.
- **A choice of database in `apps/IdP`.** `IdP:Storage:Provider` is `MongoDB`, `PostgreSql`, `Sqlite` or `InMemory`.
  Without it, the IdP uses the database that has a connection string, and a SQLite file when none has, so it runs with
  no other server. Before, it needed MongoDB. The tables are created by migrations at startup.
- **A setup code for the first administrator of `apps/IdP`.** Without `IdP:Admin:Password`, the IdP no longer writes a
  generated password to the log. It writes a setup code, which works once and expires, for the new `/setup` page.
- **Users of LDAP directories in `apps/IdP`.** The users of Active Directory, OpenLDAP and others sign in with the
  password they have there. Their accounts, groups and attributes are copied on each sign-in, and an optional
  synchronization disables the ones that leave.
- **An LDAP server in `apps/IdP`.** Applications that only speak LDAP read the users and groups, with accounts created in
  the administration console. It is read-only, needs TLS and is off by default. Applications can also check the password
  of a user with a bind, when `IdP:Ldap:AllowUsers` allows it and the user has no second factor.
- **Trusted issuers and `client_secret_jwt` in `apps/IdP`.** The administration console manages the issuers whose JWTs
  clients exchange for access tokens (RFC 7523), and adds symmetric keys to clients, stored encrypted with Data
  Protection.
- **Public keys of clients in `apps/IdP`.** The administration console and its API register the JSON Web Key or the
  certificate that a client signs with, for `private_key_jwt` and signed request objects. Before, only `IdP:Seed` could.

- **Rotation and revocation of signing keys in `apps/IdP`.** *Signing keys* shows the state and dates of each key, and
  an administrator can rotate one or revoke it, in the console and in the administration API. `IdP:SigningKeys` sets how
  long the keys sign and stay published. See [Signing keys](apps/IdP/README.md#signing-keys).
- **Post-quantum signatures in `apps/IdP`.** With `IdP:SigningAlgorithms`, the IdP also signs with ML-DSA, for the clients
  and APIs that choose it in the administration console, which now lists the algorithms instead of asking to write them.
  Clients register ML-DSA keys and certificates, and trusted issuers ML-DSA key sets. RS256 is still the default. See
  [Post-quantum signatures](apps/IdP/README.md#post-quantum-signatures).
- **SAML 2.0 in `apps/IdP`.** Applications that do not know OpenID Connect sign users in with SAML, built on the new
  package `MinApiLib.Saml`: signed and encrypted assertions, attributes to choose, single logout, and metadata to give and to
  import. Its certificate is managed in the administration console. The tables and collections are created at startup. See
  [SAML applications](apps/IdP/README.md#saml-applications).
- **The protocol of each client in `apps/IdP`.** A new client is of OpenID Connect, OAuth 2.0/2.1 or SAML 2.0, and the form
  has only what it needs. The clients created before are of OpenID Connect and do not change. `protocolType` cannot change
  after a client is created, and the administration API refuses other values.
- **Security review of `apps/IdP`.** The role of administrator is checked in the database on every request. SCIM tokens
  cannot manage administrators. A new password or disabling a user revokes its refresh and reference tokens. The codes of
  an authenticator work once and their failures count for the lockout. External sign-ins ask for the second factor and
  link by e-mail only verified addresses. Pages have a content security policy, and the sign-in forms a limit of requests.
  The tests are in `tests/IdP.Tests/Security`. See [Security](apps/IdP/README.md#security). When updating:
  - `IdP:Issuer` is required with an SMTP server. The IdP does not start without it.
  - Without an SMTP server, the e-mails are in the log only in development, or with `IdP:Email:LogContents`.
  - Users write only the attributes of `IdP:Profile:EditableAttributes`. The others stay, read-only for them.
  - Provisioning of administrators through SCIM needs `IdP:Scim:AllowAdministrators`.
  - Changing a credential more than 15 minutes after signing in asks to sign in again.
  - `IdP:DataProtection:Certificate` encrypts the keys in the database. Without it, the IdP warns at startup.
- **.NET 11 in `apps/IdP`.** The application, its Docker image and the samples run on .NET 11. The packages still target
  `net10.0` and `net11.0`.

### Protocol

- **Clients of OAuth 2.0 only.** With `ProtocolType = "oauth"`, a client cannot have the scope `openid` and takes no part in
  the logout. Before, the endpoints refused every protocol other than `oidc`.
- **OAuth 2.1 client by client.** `Client.RequireOAuth21` refuses what OAuth 2.1 removed. Off by default.
- **Authorization server metadata (RFC 8414).** `/.well-known/oauth-authorization-server`, with the switch of the discovery
  endpoint.
- **Rotating and revoking automatic signing keys.** `ISigningKeyManager` has `RotateAsync`, `RevokeAsync` and
  `GetManagedKeysAsync`, and `SerializedKey` has `Retired`, which your own `ISigningKeyStore` must keep. The Entity
  Framework tables have a new column, `SigningKeys.Retired`, which needs a migration. See
  [Rotating and revoking a key](docs/topics/crypto.md#rotating-and-revoking-a-key).
- **Post-quantum signatures (ML-DSA, RFC 9964).** ML-DSA-44, ML-DSA-65 and ML-DSA-87 for the tokens, with automatic keys,
  keys of the host or certificates, and for client assertions, request objects, trusted issuers and DPoP proofs. They need
  a platform with ML-DSA, such as OpenSSL 3.5, on .NET 10 or .NET 11; elsewhere they are not announced.
  `MinApiLib.Oidc.DPoP` has `DPoPKey.CreateMLDsa()`, and `MinApiLib.Oidc.Authentication` accepts the identity tokens. See
  [Post-quantum signatures](docs/topics/crypto.md#post-quantum-signatures).
- **No tokens in the log.** At the `Trace` level, the log had the whole tokens and authorization codes. Now it has only
  their last four characters, and nothing of the ones the local APIs receive.
- **`sid` in the identity tokens.** The identity and access tokens of a user always carry the `sid` of the session, as
  front- and back-channel logout need. Before, they only did with `Endpoints.EnableCheckSessionEndpoint`, which is off
  by default. `session_state` still depends on it.
- **Expired keys and request objects.** A request object signed with a key whose secret has expired is refused, as a
  client assertion already was.
- **EC certificates of clients.** A client can authenticate and sign request objects with the EC key of its certificate.
  Before, the server only verified the signatures of RSA certificates.
- **JWT bearer grant (RFC 7523).** `urn:ietf:params:oauth:grant-type:jwt-bearer` with JWTs of `TrustedIssuer`s, off by
  default: `AddInMemoryTrustedIssuers()` or `AddTrustedIssuerStore<T>()`. See
  [docs/topics/jwt_bearer_grant.md](docs/topics/jwt_bearer_grant.md).
- **`client_secret_jwt`.** `AddClientSecretJwtAuthentication()`, with secrets of the new type `SymmetricKey`.

### New packages

- **`MinApiLib.Scim`.** SCIM 2.0 (RFC 7643, RFC 7644) server endpoints for ASP.NET Core over your own user and group
  store: `/Users` and `/Groups` with filters, paging, sorting, `PATCH` and `.search`, the enterprise user extension,
  discovery (`/ServiceProviderConfig`, `/ResourceTypes`, `/Schemas`) and SCIM errors. The host implements
  `IScimUserProvider`, `IScimGroupProvider` and `IScimAuthenticator`; the package parses the filters, applies the
  PATCH operations and projects the attributes. See [its README](src/MinApiLib.Scim/README.md).
- **`MinApiLib.Scim.MongoDB`.** Translates SCIM filters and sorts into MongoDB queries through a map of the supported
  attributes. See [its README](src/MinApiLib.Scim.MongoDB/README.md).
- **`MinApiLib.Oidc.Identity`.** ASP.NET Core Identity for the server, over any Identity store:
  `AddAspNetIdentity<TUser>()` registers a profile service with the users' claims, a factory for the server session,
  a check of the session cookie against the security stamp, and the resource owner password grant. The profile
  service is meant to be derived from. See [its README](src/MinApiLib.Oidc.Identity/README.md).
- **`MinApiLib.Oidc.Identity.MongoDB`.** ASP.NET Core Identity stores on MongoDB (`AddMongoStores<TUser, TRole>()`):
  passwords, lockout, e-mail and phone, TOTP, recovery codes, passkeys, external logins, roles and claims, in one
  document per user. Its models, `OidcIdentityUser` and `OidcIdentityRole`, are in `MinApiLib.Oidc.Identity`. See
  [its README](src/MinApiLib.Oidc.Identity.MongoDB/README.md).
- **`MinApiLib.Oidc.Server.EntityFramework`, `MinApiLib.Oidc.Identity.EntityFramework` and
  `MinApiLib.Scim.EntityFramework`.** The stores of the server and of ASP.NET Core Identity, and the SCIM filters, on
  Entity Framework Core, in a context of the host. Tested on SQLite and PostgreSQL.
- **`MinApiLib.Saml`.** The SAML 2.0 messages of an identity provider: requests, signed and encrypted assertions, single
  logout and metadata. It has no endpoints.
- **`MinApiLib.Ldap`.** A managed LDAPv3 client without native libraries: simple bind, paged search, StartTLS and LDAPS,
  with filters and distinguished names. See [its README](src/MinApiLib.Ldap/README.md).
- **`MinApiLib.Ldap.Server`.** A read-only LDAPv3 server for .NET hosts. The host implements `ILdapContainer` and
  `ILdapAuthenticator`; the server has the protocol, the filters, the pages and the limits. See
  [its README](src/MinApiLib.Ldap.Server/README.md).
- **`MinApiLib.Oidc.Redis`.** Redis replay caches: `AddRedisReplayCache()` for the server and
  `AddRedisDPoPReplayCache()` for APIs that use `MinApiLib.Oidc.JwtBearer`. Each DPoP proof and client assertion is
  recorded with one `SET NX`, so it is accepted once across every instance. They share the connection of the Redis
  distributed cache (`AddStackExchangeRedisCache`). See [its README](src/MinApiLib.Oidc.Redis/README.md).

### Moving from IdentityServer4

Read this before you move a host from IdentityServer4 4.1.2 to `MinApiLib.Oidc.Server`:

- Rename the API. `AddIdentityServer()`, `UseIdentityServer()` and `IdentityServerOptions` become `AddOidcServer()`,
  `UseOidcServer()` and `OidcServerOptions`, and the `IdentityServer4.*` namespaces become
  `MinApiLib.Oidc.Server.Features.*` and `MinApiLib.Oidc.Server.Core.*`, by feature. The
  [server README](src/MinApiLib.Oidc.Server/README.md#coming-from-identityserver) maps every name. The types a host
  most often uses or replaces are in `Core`, because more than one protocol area needs them:
  - `IOidcServerInteractionService`, `IDeviceFlowInteractionService`, `IPersistedGrantService`, `ConsentResponse`
    and the login and consent events in `MinApiLib.Oidc.Server.Core.Interaction`;
  - `IUserSession`, `LogoutRequest` and the back-channel logout services in `MinApiLib.Oidc.Server.Core.Sessions`;
  - `IExtensionGrantValidator`, `GrantValidationResult`, `ValidatedTokenRequest` and `IRedirectUriValidator` in
    `MinApiLib.Oidc.Server.Core.Validation`;
  - the device flow store and code services in `MinApiLib.Oidc.Server.Core.DeviceFlow`;
  - the local API authentication handler in `MinApiLib.Oidc.Server.LocalApi`.
- Replace `using IdentityModel;` with `using MinApiLib.Oidc.Server.Core.IdentityModel;`. The server does not depend
  on the `IdentityModel` package.
- Rename the local API scope. A client that calls the server's own APIs with the `IdentityServerApi` scope needs
  `OidcServerApi`; the other values that carried the product name are listed in the server README.
- Map the endpoints. Call `app.MapOidcServer()` as well as `app.UseOidcServer()`. Custom endpoints are MinApiLib
  endpoint records instead of `IEndpointHandler`.
- Move to `MinApiLib.Oidc.Identity` for ASP.NET Core Identity. Its `AddAspNetIdentity<TUser>()` takes the place of
  IdentityServer's, with a profile service, the password grant and a session check against the security stamp; it is
  not a port of `IdentityServer4.AspNetIdentity` and does not use `SignInManager`.
- Opt in to deprecated flows. Clients that use the implicit flow, access tokens from the authorize endpoint, or the
  password grant need the new client flags (see [Deprecated flows](#deprecated-flows)).
- Replace `ISystemClock` with `TimeProvider`.
- Check persisted grants. They are serialized with System.Text.Json instead of Newtonsoft.Json; verify that grants
  stored by IdentityServer4 still deserialize, or let them expire, before switching a production store.
- Fix invalid options. Startup fails on inconsistent options (see [Configuration](#configuration)).
- Review [Changed behaviour](#changed-behaviour) and [API changes](#api-changes).

### Packages

- **Target frameworks.**
  - Targets `net10.0` and `net11.0`, with C# `latest`.
  - Nullable reference types are enabled in every library.
  - The SDK is pinned in `global.json`.
  - The package id prefix is configurable with `PackageIdPrefix`.
  - There are no Entity Framework packages, quickstart UI or templates.
- **Dependencies.**
  - Microsoft.IdentityModel 8.x replaces the vulnerable versions IdentityServer4 pinned.
  - System.Text.Json replaces Newtonsoft.Json.
  - `TimeProvider` replaces `ISystemClock`.
  - The protocol constants and helpers the server needs (`OidcConstants`, `JwtClaimTypes`, `CryptoRandom`, ...)
    are derived from IdentityModel 7.0.0 (Apache-2.0) and live in the server, in the
    `MinApiLib.Oidc.Server.Core.IdentityModel` namespace, so hosts can still reference `IdentityModel` or
    `Duende.IdentityModel` for client code.
- **Builds and packaging.**
  - Builds are reproducible.
  - Versions come from git tags (MinVer, default settings: `X.Y.Z` tags, `-alpha.0.<height>` pre-releases).
  - Packages ship Source Link with `.snupkg` symbols, XML documentation and a README.
  - `LICENSE` and `NOTICE` carry the Apache-2.0 license, Copyright (c) Fernando Escolar, and the attribution of the
    code derived from IdentityServer4 and IdentityModel to Brock Allen and Dominick Baier. The source files derived
    from them carry the original copyright header and say that they were modified.
  - Assemblies are not strong-name signed.
- **`MinApiLib.Oidc.Server`.** The server, in one package, built on [MinApiLib](https://github.com/fernandoescolar/MinApiLib)
  endpoint records and attribute-based dependency injection (see [Hosting](#hosting)).
  - Its integration test suite, in `tests/MinApiLib.Oidc.Server.IntegrationTests`, derives from IdentityServer4's.
  - `options.Authentication.EnforceAcrValues`, off by default, makes `acr_values` required: a session whose `acr`
    is not one of them goes back to the login page once (step-up), and then the client gets
    `unmet_authentication_requirements`, which is now returned to the client's redirect URI.
- **`MinApiLib.Oidc.Server.MongoDB`.** MongoDB stores for clients, resources, CORS origins, persisted
  grants, device codes and the signing keys of automatic key management, with TTL indexes that expire grants and
  device codes. Its tests run against MongoDB in Docker (Testcontainers).
  - `GrantWriteBatching`, off by default, writes refresh tokens and consents in batches, one bulk write per batch,
    with System.Reactive. The instance that stored a grant reads it from memory until its batch is written; removing
    grants is never batched, and the queued batches are written when the host stops.
- **Client packages.** `HttpClient` handlers that send access tokens, for any OpenID Connect server, as bearer
  tokens or DPoP-bound, handling `DPoP-Nonce`:
  - `MinApiLib.Oidc.Http`, without ASP.NET Core: client credentials tokens (`AddClientCredentialsTokens`,
    `AddClientCredentialsTokenHandler`), cached and renewed, and the `AccessTokenHandler` and `TokenEndpointClient`
    to build other handlers on.
  - `MinApiLib.Oidc.Authentication`: the signed-in user's tokens (`AddOpenIdConnectTokens`,
    `AddUserAccessTokenHandler`). It refreshes them, updates the session and binds the authorization code to the
    DPoP key (`dpop_jkt`).
- **`MinApiLib.Oidc.DPoP`.** DPoP keys, proofs, RFC 7638 thumbprints, nonces and the names of RFC 9449,
  shared by the client packages and `MinApiLib.Oidc.Server`, and `DPoPProofValidator` with a replay cache for
  servers that validate proofs. The server's `DefaultDPoPProofValidator` and `MinApiLib.Oidc.JwtBearer` both use it,
  so the token endpoint and the APIs check proofs the same way: `htu` matches with scheme and host case-insensitive
  and the path exact.
- **`MinApiLib.Oidc.JwtBearer`.** DPoP for APIs on ASP.NET Core JWT bearer authentication:
  `AddJwtBearer().AddDPoP()` accepts `Authorization: DPoP`, validates the proof against `cnf.jkt`, rejects DPoP-bound
  tokens sent as bearer tokens, can require DPoP-bound tokens only or API-issued nonces, and announces both schemes in
  its challenges. The API sample uses it.
- **Samples.** `samples/` has a server, a web client, an API and a worker that show the code flow, client
  credentials and API calls with bearer and DPoP-bound access tokens, in memory or on MongoDB. The server's users
  are in ASP.NET Core Identity and sign in with a password or a passkey; a client that asks for `acr_values=phr` gets
  a passkey-only sign-in, and the tokens carry `amr` and `acr`.

### Hosting

- **Endpoint routing.** Every protocol endpoint is a MinApiLib endpoint record for the HTTP methods it supports,
  mapped by `MapOidcServer()` with its `/connect/mtls/...` alias. Other methods get a routing 405.
  - `UseOidcServer()` adds the middleware: base URL, CORS, authentication and mutual TLS. `IdentityServerMiddleware`
    is gone: the authentication service ends the session and sends the back-channel logout notifications when the
    host signs out, once per request, and the protocol endpoints keep the check session cookie in sync.
  - A host that forgets `MapOidcServer()` fails to start with a clear `InvalidOperationException`.
- **Per-endpoint policies.** `MapOidcServer()` returns a conventions builder, with `ForEndpoint(name)` for one
  endpoint, so you can apply ASP.NET Core policies such as rate limiting or output caching.
  `OidcServerConstants.EndpointNames` is public.
- **Endpoint results.** Every endpoint result is an ASP.NET Core `IResult`.
- **Back-channel logout.** Notifications are sent from a background service (`Channel<T>`), so slow clients no longer
  delay the user's sign-out. Set `Authentication.SendBackChannelLogoutNotificationsInBackground = false` to send them
  inline.
- **Issuer service.** The new `IIssuerNameService` resolves the issuer. With `IssuerUri` configured, tokens can be
  created outside an HTTP request.

### Added

- **Pushed authorization requests (RFC 9126).**
  - `/connect/par` requires client authentication and issues single-use request URIs.
  - It applies the lessons of GHSA-mxv6-xwqj-ww2p: the pushed request is bound to the authenticated client, it
    accepts no unregistered redirect URIs, and it is consumed on success and on error.
  - Configured with `Client.RequirePushedAuthorization` and `PushedAuthorizationOptions.Required`.
- **DPoP (RFC 9449).**
  - Full proof validation and `cnf.jkt` binding. Access tokens have type `DPoP`.
  - `dpop_jkt` at the authorize endpoint and proofs at PAR bind the authorization code to the key.
  - Refresh tokens of public clients are bound to the key.
  - `Client.RequireDPoP`.
  - The userinfo endpoint and the Local API handler enforce the binding (lesson of CVE-2024-49755).
- **Resource indicators (RFC 8707).**
  - The `resource` parameter is accepted at the authorize and token endpoints.
  - The access token audience is narrowed to the requested APIs.
  - `ApiResource.RequireResourceIndicator`.
- **Token exchange (RFC 8693).**
  - The `urn:ietf:params:oauth:grant-type:token-exchange` grant is built in: `GrantTypes.TokenExchange`.
  - Access tokens, JWTs and identity tokens of the server are accepted as `subject_token`; an `actor_token` turns
    the impersonation into a delegation with an `act` claim, nested for chains, and `may_act` is enforced.
  - `audience` and `resource` select the API resources; `issued_token_type` is in the response. No refresh tokens.
  - `OidcServerOptions.TokenExchange` (`Enabled`, `SubjectTokenTypes`, `ActorTokenTypes`, `RequireActorToken`);
    `ValidatedTokenRequest.TokenExchange` for custom validators.
- **Automatic signing key rotation.**
  - Keys are created, announced, rotated, retired and deleted on a schedule.
  - Private keys are protected with ASP.NET Core data protection.
  - Keys are stored through `ISigningKeyStore`, on the file system by default.
  - Off by default: `KeyManagementOptions.Enabled`.
- **Issuer in authorization responses (RFC 9207).** On by default
  (`EmitIssuerIdentificationResponseParameter`) and advertised in discovery.
- **`client_id` at the end session endpoint (RP-Initiated Logout 1.0).**
  - It validates `post_logout_redirect_uri` without an `id_token_hint`.
  - The sign-out prompt is skipped only with a valid `id_token_hint` (`LogoutRequest.ClientAuthenticated`).
- **Custom `prompt` values.**
  - `UserInteraction.PromptValuesSupported` lists the accepted values; discovery publishes them as
    `prompt_values_supported`.
  - `AddPromptRedirect(prompt, url)` sends the user to a page. `AddPromptHandler<T>(prompt)` registers an
    `IAuthorizePromptHandler` for full control.
  - Use it for the OpenID Connect `create` value or an application-specific one such as `register`.
- **Nonce pattern.**
  - `/connect/nonce`, the `urn:auth:nonce` grant and the `login_hint_token` parameter let a client turn an access
    token into an interactive sign-in.
  - Nonces are single use, expire, and respect the target client's login policies.
- **Mutual TLS.**
  - `X509ThumbprintSecretValidator` also accepts SHA-256 thumbprints.
  - `StrictRedirectUriValidatorAppAuth` follows RFC 8252 for native apps.
- **Device flow.** `user_code` lookups are rate limited per user or IP (`DeviceFlowOptions.UserCodeMaxFailedAttempts`).
- **Discovery.** It publishes `request_object_signing_alg_values_supported`,
  `token_endpoint_auth_signing_alg_values_supported`, `pushed_authorization_request_endpoint` and
  `dpop_signing_alg_values_supported`.

### Deprecated flows

OAuth 2.1 and RFC 9700 deprecate these flows. They remain available for existing clients behind client flags that
default to `false`. `AllowImplicitFlow` and `AllowResourceOwnerPasswordFlow` are new: IdentityServer4 only needed the
grant type in `AllowedGrantTypes`. A client that lists the grant type without its flag fails configuration validation, and the
endpoints check the flags again on every request. The deprecated response and grant types are not published in
discovery.

| Flow | Client configuration |
|---|---|
| Implicit (`id_token`, `id_token token`, `token`) | `GrantTypes.Implicit` and `AllowImplicitFlow = true` |
| Access tokens from the authorize endpoint (`token`, `id_token token`, `code token`, `code id_token token`) | `AllowAccessTokensViaBrowser = true` (as in IdentityServer4) |
| Resource owner password credentials | `GrantTypes.ResourceOwnerPassword`, `AllowResourceOwnerPasswordFlow = true`, and an `IResourceOwnerPasswordValidator` (`AddResourceOwnerValidator<T>()`) |
| PKCE `plain` | `AllowPlainTextPkce = true` (unchanged) |

An implicit request with the `openid` scope must carry a `nonce`. Without an `IResourceOwnerPasswordValidator`, the
password grant answers `unsupported_grant_type`. The `password` parameter is removed from the logs by default.

### Security fixes

- **Inherited from IdentityServer4.**
  - Open redirect in `IsLocalUrl` (CVE-2024-39694).
  - The error page no longer receives the client redirect URI for unsafe errors (upstream PR #1933).
  - `client_credentials` clients must have a secret (PR #1796).
  - The AppAuth validator checks post-logout URIs against `PostLogoutRedirectUris` (PR #619).
  - The authorization parameters message store now deletes its entries.
- **Mutual TLS.** The certificate is trusted only on the mTLS endpoints, after the certificate scheme authenticated
  it.
- **Replay of DPoP proofs and client assertions.** The replay check read the cache and then wrote to it, so
  concurrent requests with the same DPoP proof or the same `private_key_jwt` assertion could all be accepted.
  `IReplayCache.TryAddAsync` checks and records in one operation. `DefaultReplayCache` and
  `DistributedDPoPReplayCache` make it atomic within a process. `IDistributedCache` has no atomic add, so servers
  and APIs on several instances need an `IReplayCache` or `IDPoPReplayCache` built on an atomic operation of their
  store: `MinApiLib.Oidc.Redis` provides both for Redis. Custom `IReplayCache` implementations keep compiling: the new member has a default
  implementation, which is not atomic.
- **Refresh tokens.**
  - Reusing a rotated refresh token revokes the subject's refresh tokens for that client.
  - Scopes are revalidated on refresh.
  - A narrower `scope` is accepted.
  - Each access token gets a new `jti`.
- **Authorization codes.** A redeemed code is kept as consumed. A second redemption is rejected and revokes the
  tokens issued from it.
- **JWT-secured authorization requests.** `request_uri` must be registered in `Client.RequestUris`. Fetching it
  follows no redirects and connects only to public IP addresses.
- **Redirect URIs.** Path and query are compared exactly, fragments are rejected, and loopback rules follow
  RFC 8252.
- **Token types.**
  - Logout tokens use `typ: logout+jwt`.
  - Introspection of reference tokens keeps `cnf`.
  - Access tokens always carry an audience (RFC 9068).
- **Client authentication.** Using two client authentication methods at once is rejected.
- **Input lengths.** `state` has a length limit.
- **Logging.** Sensitive values are filtered from the logs: codes, verifiers, secrets, refresh tokens, passwords and
  `login_hint_token`.
- **Startup warnings.** Outside Development, startup warns about a missing `IssuerUri`, the in-memory grant store and
  the developer signing credential.

### Changed behaviour

- **Session Management is opt-in.** `Endpoints.EnableCheckSessionEndpoint` defaults to `false`: no check session
  endpoint, no `check_session_iframe` in discovery, no `idsrv.session` cookie and no `session_state` in authorize
  responses. Browsers that block third-party cookies break the check session iframe; set it to `true` for clients
  that still use it.
- **Check session iframe and CSP.** The `Content-Security-Policy` header of the check session page carries the hash
  of the page's script, computed when the page is loaded. The hash written in the code did not match the script, so
  browsers that apply CSP level 2 blocked the iframe.
- **Unknown `prompt` values.** They return `invalid_request` unless registered as custom prompt values.
- **Redirects after POST.** They use HTTP 303 instead of 302.
- **Authorization responses.** They include `iss`.
- **Discovery.** `code_challenge_methods_supported` lists only `S256`.
- **Refresh token reuse.** It signs the user out of that client: the subject's refresh tokens for the client are
  revoked. A refresh fails with `invalid_scope` if the client lost access to a granted scope.
- **Mutual TLS clients.** A client that calls `/connect/token` directly no longer authenticates with its
  certificate. It must use the mTLS endpoint or domain.
- **Back-channel logout.** Notifications arrive shortly after the sign-out response instead of before it.
- **Sign-out prompt.** `LogoutRequest.ShowSignoutPrompt` is `true` unless the request has a valid `id_token_hint`.
- **Endpoints and tokens.**
  - The PAR endpoint is enabled by default.
  - A client that sends a `DPoP` header receives `DPoP` tokens.
  - `IReplayCache` is always registered.
- **Disabled endpoints.** A disabled endpoint answers 404.
- **Unsupported methods.** A request with a method the endpoint does not support gets a routing 405 with an `Allow`
  header, instead of a 405 or a 400 `invalid_request` from the endpoint.
- **End session POST.** A `POST` to `/connect/endsession` without a form body gets 415, like the other form
  endpoints, instead of failing while reading the form.
- **Device flow denial.** `IDeviceFlowInteractionService.HandleRequestAsync` honours `ConsentResponse.Error`: the
  device gets `access_denied` and the result has `IsAccessDenied`. Before, a response with an error and scopes
  authorized the device. As at the authorize endpoint, leaving out a requested `Required` scope also denies it, and
  with `RememberConsent` and a client that allows it, the consent is stored.
- **In-memory stores.** `InMemoryPersistedGrantStore` and `InMemoryDeviceFlowStore` remove expired entries when a
  new one is stored, at most once a minute. Both take an optional `TimeProvider`.
- **Return URL parsers.** An `IReturnUrlParser` registered before `AddOidcServer()` is added next to the OpenID
  Connect parser instead of replacing it.
- **Device flow limit.** `DeviceFlowOptions.UserCodeMaxFailedAttempts` can be `0`, which disables the limit, as its
  documentation said. The options validator rejected it.
- **`invalid_client` with the `Authorization` header.** The token, device authorization, nonce and revocation
  endpoints answer `401` with `WWW-Authenticate: Basic realm="OidcServer"` when a client that sent its credentials
  in the `Authorization` header fails to authenticate, as RFC 6749 section 5.2 requires; credentials in the body
  still get `400`. The PAR endpoint, which answers `401` either way, now sends the challenge too. IdentityModel
  reports a `401` as an HTTP error (`ErrorType.Http`); the `invalid_client` error is in its `Json`.
- **Login and logout URLs.** `UserInteraction.LoginUrl`, `LogoutUrl` and `LoginReturnUrlParameter` default to
  `/account/login`, `/account/logout` and `returnUrl`, and the session cookie handler takes them from there. Before,
  they were copied from the cookie handler, whose defaults are `/Account/Login`, `/Account/Logout` and `ReturnUrl`.
- **Events.** The server raises `UserLogoutSuccessEvent` when a signed-in user signs out of its cookie scheme,
  `ConsentGrantedEvent` and `ConsentDeniedEvent` at the authorize endpoint and in the device flow, and
  `GrantsRevokedEvent` from `RevokeUserConsentAsync`. They were left to the host's pages; a page that still raises
  them reports each twice.
- **Null handling.** Places that could throw `NullReferenceException` now throw `InvalidOperationException` with a
  message.
- **Log events.** Log messages have new event ids. Interaction errors are logged as "Interaction error: …".

### Configuration

- **Options validation.** `OidcServerOptions` is validated at startup (`IValidateOptions` + `ValidateOnStart`).
  Each of these stops the host:
  - an issuer that is not an absolute URL;
  - non-positive lifetimes or limits;
  - symmetric DPoP algorithms;
  - inconsistent key management settings.
- **Explicit `TimeProvider`.** `TimeProvider.System` is registered explicitly.
- **Nonce endpoint.** `EnableNonceEndpoint = false` disables it.

### API changes

Beyond the renames in the [server README](src/MinApiLib.Oidc.Server/README.md#coming-from-identityserver):

- **Removed.**
  - `IEndpointRouter`, `IEndpointHandler` and `AddEndpoint<T>()`: endpoints are MinApiLib endpoint records.
  - `Client.PairWiseSubjectSalt` and `SubjectTypes`, because pairwise subjects were never implemented.
  - The obsolete `PrincipalExtensions.GetName`.
  - The CIBA, dynamic client registration and `Algorithms` constants of `OidcConstants`, which nothing used:
    `BackchannelAuthenticationRequest`, `BackchannelAuthenticationRequestErrors`,
    `BackchannelAuthenticationResponse`, `BackchannelTokenDeliveryModes`, `RegistrationResponse`, `ClientMetadata`,
    `Algorithms`, `GrantTypes.Ciba`, `TokenRequest.AuthenticationRequestId` and the CIBA entries of `Discovery`.
- **Renamed.**
  - The builder extension classes: `OidcServerBuilderExtensionsCore`, `...Additional`, `...Crypto` and
    `...InMemory` are `OidcServerBuilderCoreExtensions`, `OidcServerBuilderCustomServiceExtensions`,
    `OidcServerBuilderSigningKeyExtensions` and `OidcServerBuilderInMemoryExtensions`. Only code that calls the
    methods as static methods of the class needs the change.
  - `CspLevel` moved from `MinApiLib.Oidc.Server.Core.Models` to `MinApiLib.Oidc.Server.Core.Configuration`, next
    to `CspOptions`.
- **Constructors.**
  - Several constructors take `IIssuerNameService` instead of `IHttpContextAccessor`: `OidcServerTools`,
    `JwtRequestValidator`, `PrivateKeyJwtSecretValidator`, `LogoutNotificationService` and `DefaultTokenService`.
  - `EndSessionRequestValidator` takes `IClientStore`.
  - `AuthorizeInteractionResponseGenerator` takes `IEventService`, exposed to derived classes as `Events`.
- **Interfaces.**
  - Store interfaces return `Task<T?>` for lookups.
  - `ProfileDataRequestContext.RequestedResources` and `.ValidatedRequest` are nullable.
  - `IClaimsService.GetAccessTokenClaimsAsync` accepts a null subject.
  - Some message store members accept or return `null`.
- **New contract members.** `IRefreshTokenService.CreateRefreshTokenAsync` takes the authorized resource indicators.
  `IAuthorizationCodeStore.ConsumeAuthorizationCodeAsync`, `IAuthorizeRequestValidator` and `ITokenRequestValidator`
  gained members with default implementations.

### Internal changes

- **Feature folders.** The code is organized by protocol area (`Features/Tokens`, `Features/Authorize`, ...) with a
  shared `Core`, and the default services are registered with MinApiLib's `[RegisterInIServiceCollection]`
  attribute. Tests check that `Core` uses no feature and that no feature uses another.
- **Token request validation.** `TokenRequestValidator` is split into one validator per grant, with no per-request
  state in fields.
- **Decorators.** Keyed services replace the reflection-based decorators.
- **Logging.** All library logging uses source-generated `[LoggerMessage]` methods, declared as `ILogger` extension
  methods in the `LoggerExtensions` class of the folder that logs them.
- **Serialization.** Persisted grants use source-generated System.Text.Json contracts. A test checks that the output
  matches the reflection serializer.
- **Collections and cryptography.**
  - `FrozenSet` and `FrozenDictionary` for lookup tables.
  - `SHA256.HashData`.
  - In-box `Base64Url`.
  - `CryptographicOperations.FixedTimeEquals`.
- **Build.** Warnings are errors, the .NET analyzers run in `Recommended` mode, and code style is enforced in the
  build.
- **Removed code.** Dead code and empty or copied comments were removed.

### Tests and tooling

- **Test stack.**
  - Tests run on xUnit v3 with Microsoft.Testing.Platform.
  - Assertions use xUnit's `Assert`; FluentAssertions was removed.
  - The server's integration tests carry a small test-only protocol client ported from IdentityModel 7.0.0.
  - The client packages and `MinApiLib.Oidc.JwtBearer` are tested against a real server, in memory.
- **Hosting tests.** The integration suite runs through endpoint routing, and the hosts are disposed after each
  test.
- **Snapshots.** Snapshot tests pin the discovery document and the shape of the access token.
- **Transitive security fixes.** Central package management pins transitive packages too
  (`CentralPackageTransitivePinningEnabled`). `Microsoft.Bcl.Cryptography`, which `Microsoft.IdentityModel.Tokens`
  brings in, is pinned to 10.0.16 and 11.0.1 for CVE-2026-128145.
- **Mutation testing.** Stryker.NET is installed as a local tool and configured in `stryker-config.json`.
- **New tests.** New tests cover every security fix and new feature. Each fix was checked by reverting it and seeing
  a test fail.
