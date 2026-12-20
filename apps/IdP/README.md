# MinApiLib IdP

An OpenID Connect identity provider in one application: the server of
[MinApiLib.Oidc.Server](../../src/MinApiLib.Oidc.Server/README.md) on MongoDB, PostgreSQL or a SQLite file, users with passwords,
authenticator apps (TOTP) and passkeys, sign-in through external OpenID Connect providers, applications of
OpenID Connect, OAuth 2.0 and SAML 2.0, an account console for the users,
an administration console, a JSON administration API and a SCIM 2.0 API for provisioning. The pages are React +
TypeScript + Tailwind, built by Vite. It ships as a Docker image, so it can be run as it is, like Keycloak, and configured through environment
variables.

```bash
docker run -p 8080:8080 -v idp-data:/data \
  ghcr.io/fernandoescolar/minapilib-oidc-idp
```

Open http://localhost:8080 and create the administrator with the setup code, which is in the log of the container. The
administration console is at `/admin`. See [The first administrator](#the-first-administrator).
It needs nothing else: without a connection string, everything is in a SQLite file in the `/data` volume.
[docker-compose.yml](docker-compose.yml) starts it together with MongoDB, and
[docker-compose.postgres.yml](docker-compose.postgres.yml) with PostgreSQL:

```bash
docker compose -f apps/IdP/docker-compose.yml up
```

## What it does

| Area | Features |
|---|---|
| Protocol | Everything in `MinApiLib.Oidc.Server`: authorization code with PKCE, client credentials, refresh tokens, JWT bearer (RFC 7523), device flow, hybrid, `private_key_jwt` and `client_secret_jwt`, PAR, DPoP, resource indicators, introspection, revocation, userinfo, front- and back-channel logout, automatic signing key rotation. Discovery at `/.well-known/openid-configuration`, and for OAuth 2.0 at `/.well-known/oauth-authorization-server` |
| SAML 2.0 | Identity provider for the applications that do not know OpenID Connect: sign-in from the application or from here, signed and encrypted assertions, attributes to choose, single logout, metadata to give and to import. See [SAML applications](#saml-applications) |
| Sign-in | User name or e-mail and password, with lockout; a second factor with an authenticator app (TOTP) and recovery codes; passkeys (WebAuthn), as the only factor and for `acr_values=phr`; the password of an LDAP directory (Active Directory, OpenLDAP); external OpenID Connect providers (Google, Microsoft Entra ID, another instance of this server, ...), configured at run time; `acr_values=mfa` to require a second factor; `acr_values=idp:<alias>` to skip the login page |
| Accounts | The first administrator with a setup code; self-registration (optional, with or without e-mail verification), e-mail verification, forgotten password, consent page with remembered consents, device verification page |
| Account console (`/account`) | Profile and the attributes about it, e-mail change with verification, password, authenticator app, passkeys, applications with access (revoke), linked external accounts, sign out everywhere, own activity |
| Administration console (`/admin`) | Dashboard; clients of OpenID Connect, OAuth 2.0/2.1 and SAML 2.0 (every setting, secrets shown once); the certificates of SAML; identity resources, API scopes and API resources; trusted issuers of the JWT bearer grant; users (credentials, roles, groups, claims, attributes, passkeys, linked accounts, sessions, activity, disable, delete); roles; groups (roles and members); external identity providers; LDAP directories; the accounts of the LDAP server; sessions and tokens (revoke); signing keys; audit events with filters |
| Administration API (`/api/admin`) | The same operations as JSON. From the console, with the session cookie and an antiforgery header; from scripts, with an access token of this server for the `OidcServerApi` scope issued to a user with the `admin` role |
| SCIM provisioning (`/scim/v2`) | SCIM 2.0 (RFC 7643, RFC 7644) for Microsoft Entra ID, Okta and other provisioning systems: `/Users` and `/Groups` with filters, paging, sorting, `PATCH` and `.search`, the enterprise user extension, discovery (`/ServiceProviderConfig`, `/ResourceTypes`, `/Schemas`). Authenticated by SCIM tokens created in the administration console. See [SCIM provisioning](#scim-provisioning) |
| LDAP server | Read-only LDAPv3 over TLS with the users and groups, for applications that only speak LDAP. Off by default. See [LDAP server](#ldap-server) |
| Operations | One database for everything, data protection keys included: MongoDB, PostgreSQL, SQLite or memory (see [Storage](#storage)); Redis for the distributed cache and the replay cache, so several instances can run together; `/health`; events kept for a configurable number of days; forwarded headers for reverse proxies; e-mails through SMTP, or to the log in development |

The users' claims come from the user document: `sub`, `name`, `given_name`, `family_name`, `preferred_username`,
`email`, `email_verified`, `phone_number`, `phone_number_verified`, `role` (the user's roles and those of its groups),
`groups`, every free attribute (`picture`, `locale`, `department`, ...) under its own name, and the extra claims an
administrator adds. The standard identity resources (`openid`, `profile`, `email`, `phone`) and a `roles` resource
(`role`, `groups`) are created at startup; a client gets a claim when one of its allowed scopes includes it.

## Configuration

Everything is in the `IdP` section of `appsettings.json`, so as environment variables the keys are `IdP__...`.

| Setting | Default | Meaning |
|---|---|---|
| `IdP__Storage__Provider` | by the connection strings | `MongoDB`, `PostgreSql`, `Sqlite` or `InMemory`. See [Storage](#storage) |
| `ConnectionStrings__Mongo` | none | The MongoDB connection string |
| `ConnectionStrings__Postgres` | none | The PostgreSQL connection string (`Host=...;Database=idp;Username=...;Password=...`) |
| `ConnectionStrings__Sqlite` | `Data Source=data/idp.db`; `/data/idp.db` in the image | The SQLite connection string. A relative path is relative to the application |
| `ConnectionStrings__Redis` | none | A Redis connection string (`host:6379,password=...`). Optional: with it, the distributed cache is in Redis and [MinApiLib.Oidc.Redis](../../src/MinApiLib.Oidc.Redis/README.md) accepts each DPoP proof and client assertion once across every instance. Set it when several instances run together |
| `IdP__Database` | `idp` | The name of the database in MongoDB |
| `IdP__Name` | `MinApiLib IdP` | Shown on the pages, in the e-mails and as the TOTP issuer |
| `IdP__Issuer` | request URL | The issuer (`iss`) and base of the endpoints. Set it to the public URL: the links of the e-mails start with it, so it is required with an SMTP server |
| `IdP__SigningAlgorithms__0`... | `RS256` | The algorithms the tokens are signed with, each with its own key. The first one is the default. See [Post-quantum signatures](#post-quantum-signatures) |
| `IdP__SigningKeys__RotationDays` | `90` | How many days a signing key signs. See [Signing keys](#signing-keys) |
| `IdP__SigningKeys__PropagationDays` | `14` | How many days the next key is published before it signs |
| `IdP__SigningKeys__RetentionDays` | `14` | How many days a key stays published after it stops signing. Longer than the lifetime of the tokens |
| `IdP__Saml__CertificateLifetimeDays` | `1095` | How many days a new certificate of SAML is valid. See [SAML applications](#saml-applications) |
| `IdP__Saml__CertificateWarningDays` | `60` | How many days before its end the console starts to warn |
| `IdP__ForwardedHeaders` | `true` | Honour `X-Forwarded-For/Proto/Host`. Set it to `false` without a reverse proxy: anybody could write them |
| `IdP__CookieSameSite` | `Lax` | `SameSite` of the session cookies. `None` lets the front-channel logout iframes work from other sites, and needs HTTPS |
| `IdP__Admin__UserName`, `IdP__Admin__Password`, `IdP__Admin__Email` | `admin`, none, none | The first administrator, created at startup when there is a password and nobody has the `admin` role |
| `IdP__Setup__Code` | generated | The code `/setup` asks for to create the first administrator, of at least 8 characters |
| `IdP__Setup__CodeLifetimeMinutes` | `60` | How long a generated setup code works |
| `IdP__Ldap__Enabled` | `false` | The [LDAP server](#ldap-server) |
| `IdP__Ldap__BaseDn` | `dc=example,dc=com` | The name everything is under |
| `IdP__Ldap__Address` | all | The address it listens on |
| `IdP__Ldap__Port`, `IdP__Ldap__TlsPort` | `389`, `636` | The port with StartTLS and the one with TLS from the start |
| `IdP__Ldap__Certificate__Path`, `__KeyPath`, `__Password` | | A PEM file and the one of its key, or a PFX file and its password. A renewed certificate is used without a restart |
| `IdP__Ldap__AllowPasswordsInClear` | `false` | Accepts passwords without TLS. Only for a trusted network |
| `IdP__Ldap__AllowUsers` | `false` | Lets applications check the password of a user with a bind |
| `IdP__Registration__Enabled` | `true` | Users can create their own account |
| `IdP__Registration__RequireEmailVerification` | `false` | A new account must verify its e-mail before signing in |
| `IdP__Password__RequiredLength`, `RequireDigit`, `RequireUppercase`, `RequireLowercase`, `RequireNonAlphanumeric` | `8`, `false`... | The password rules |
| `IdP__Password__MaxFailedAttempts`, `IdP__Password__LockoutMinutes` | `5`, `5` | Lockout: the wrong passwords and second factors count together |
| `IdP__SignIn__RequestsPerMinute` | `100` | How many times a minute one address can send the forms of the sign-in, the registration and the forgotten password. `0` for no limit |
| `IdP__SignIn__RecentMinutes` | `15` | How long after signing in a user can change its password, second factor and other ways to sign in without signing in again |
| `IdP__Profile__EditableAttributes__0`... | the ones of the OpenID Connect profile | The attributes that users write about themselves. See [Security](#security) |
| `IdP__Scim__AllowAdministrators` | `false` | Lets the SCIM tokens manage administrators |
| `IdP__DataProtection__Certificate__Path`, `__KeyPath`, `__Password` | none | The RSA certificate that encrypts the keys in the database: a PEM file and the one of its key, or a PFX file and its password |
| `IdP__DataProtection__PreviousCertificates__0__Path`... | none | The certificates used before, while there are keys encrypted with them |
| `IdP__Email__From`, `IdP__Email__FromName` | `no-reply@localhost` | The sender |
| `IdP__Email__Smtp__Host`, `Port`, `UserName`, `Password`, `UseSsl` | none, `587` | The SMTP server. Without a host, e-mails are not sent |
| `IdP__Email__LogContents` | only in development | Without an SMTP host, writes the whole e-mails to the log. Their links give access to the accounts |
| `IdP__Events__RetentionDays` | `30` | How long the audit events are kept |
| `IdP__Seed__Clients`, `IdentityResources`, `ApiScopes`, `ApiResources` | empty | Configuration created at startup when it does not exist (see below) |

The protocol options of the server (`OidcServerOptions`) are set in [Program.cs](Program.cs): automatic key
management on, `EnforceAcrValues` on, every event raised, and the pages at `/login`, `/logout`, `/consent`, `/error`
and `/device`.

### The first administrator

While nobody has the `admin` role, every page leads to `/setup`, which creates the first administrator. It asks for a
**setup code** that only who runs the server knows:

```
warn: IdP.Identity.AdminSetup[0]
      There is no administrator yet. Create it at /setup with the setup code 7KQM-X2PD-94RT, valid until 2027-01-15 09:00:00Z
```

The code works once and is stored hashed. With several instances, each one writes its own, and they all end when the
administrator is created. When it expires, opening `/setup` writes another. After 10 wrong codes from an address, or 100
in total, an instance refuses more for 15 minutes.

For an installation without people, set `IdP__Admin__Password` and the administrator is created at startup, or
`IdP__Setup__Code` to choose the code yourself.

### Security

Set these before exposing a server to the Internet:

- `IdP__Issuer`, with HTTPS.
- `IdP__DataProtection__Certificate__Path`. The keys that protect the cookies, the signing keys of the tokens and the
  stored secrets are in the same database as them, so without a certificate a copy of the database is enough to
  impersonate anybody. Keep the certificate out of the database and of its backups. Set it from the
  start: the keys created before stay unencrypted, and what they protect is only safe once it changes. The signing keys
  do on their own, every 90 days by default.
- `IdP__ForwardedHeaders=false`, when there is no reverse proxy in front.

What the server does on its own:

- **Permissions are checked in the database on every request.** A session or an access token says who the user is and
  that it was an administrator. Who loses the role, its group or the account stops at once. A refreshed access token
  carries the current roles.
- **Users cannot give themselves claims.** They write only the attributes of `IdP__Profile__EditableAttributes`:
  `nickname`, `middle_name`, `picture`, `profile`, `website`, `gender`, `birthdate`, `locale` and `zoneinfo` by default.
  An administrator, SCIM or a directory writes the others. No attribute replaces a claim of the server, such as
  `sub`, `role` or `email`.
- **SCIM tokens cannot touch administrators.** They cannot create, change or delete one, nor the groups that give the
  role, unless `IdP__Scim__AllowAdministrators` is on.
- **Changing how to sign in needs a recent sign-in**, so a session left open or stolen is not enough to keep the account.
- **A new password ends everything that was got with the old one**: the sessions, the refresh tokens and the reference
  tokens. So does disabling a user. Access tokens that are JWTs work until they expire in the APIs that do not ask this
  server, so keep their lifetime short.
- **An external account is linked by its e-mail** only when the provider is trusted and the address is verified on both
  sides. The second factor is asked for after an external sign-in too.
- **The sign-in does not tell** which accounts exist, are locked or, without the password, are disabled. The reason is in
  the audit events.

The tests that keep it so are in [tests/IdP.Tests/Security](../../tests/IdP.Tests/Security).

### The protocol of a client

A new client in the administration console starts with a question: what does the application speak? The answer cannot
change later, and the form has only what that protocol needs.

| Protocol | `protocolType` | For |
|---|---|---|
| OpenID Connect | `oidc` | Applications that sign users in. They can call APIs too. The clients created before are of this type |
| OAuth 2.0 / 2.1 | `oauth` | Applications that only need access to APIs. They cannot ask for `openid`, so they get no identity token |
| SAML 2.0 | `saml2p` | Applications that sign users in and do not know OpenID Connect |

**Require OAuth 2.1** refuses in a client what OAuth 2.1 removed: the implicit and password grants, tokens in the address of
the browser, requests without PKCE, and reusable refresh tokens of public clients. It is on in the new clients of OAuth.

### SAML applications

Company products often sign users in with SAML 2.0 only. To add one, create a client of the type **SAML 2.0**:

1. **Import metadata** in the tab *Application*, with the file that the application gives. Without one, write its entity
   ID and the address that receives the assertions (ACS).
2. Choose in *User & attributes* how the application knows the user, and the names of the attributes it expects.
3. Give the application the metadata of this server, at `<issuer>/saml/metadata`. The tab *This server* has the values one by
   one, for the applications that ask for them.

| Setting | Meaning |
|---|---|
| Identifier (NameID) | *Persistent*, the default, is a code that is different in every application. *E-mail* and *User name* say who the user is, and *Transient* changes in each session |
| Require signed requests | Refuses the requests that the application did not sign |
| Encrypt the assertions | With the certificate of the application, so the browser of the user cannot read them |
| Allow a sign-in that starts here | Users open `<issuer>/saml/start/<client id>`. Off by default: the application cannot know who started that sign-in |
| Logout URL | Where the application closes its session in the single logout |

- **An e-mail address is sent only when it is verified**, as the identifier and as an attribute. Otherwise, anybody could
  register with the address of somebody else and be that person in the application.
- **The assertions go only to the registered addresses**, whatever the request says.
- **A second factor** is asked for when the application requests the context `https://refeds.org/profile/mfa` or
  `http://schemas.microsoft.com/claims/multipleauthn`.
- **Single logout** goes through the applications with the browser, one after another, when the user signs out here or in
  one of them. If one does not answer, the user is already signed out here, but the applications after it stay open.
  Ending a session in the administration console does not tell them either. A logout that the application did not sign
  asks the user first.

**The certificate** that signs the assertions is not one of the [signing keys](#signing-keys), and it does not change on
its own, because every application has a copy. The server creates it, valid for three years, and the console warns 60 days
before it ends. To change it, in *SAML*: create the next one, wait until the applications have read the metadata again,
activate it, and delete the old one. An application that does not read metadata needs the new certificate by hand.

In the administration API, a client of SAML has its settings in `saml`. `POST /api/admin/saml/read-metadata` turns the
metadata of an application into them:

```http
POST /api/admin/clients HTTP/1.1
Content-Type: application/json

{
  "clientId": "wiki",
  "clientName": "Wiki",
  "protocolType": "saml2p",
  "saml": {
    "entityId": "https://wiki.example.com/saml",
    "consumerServices": [{ "url": "https://wiki.example.com/saml/acs", "index": 0 }],
    "userId": "email",
    "attributes": [{ "claim": "email", "name": "mail" }, { "claim": "groups", "name": "groups" }]
  }
}
```

### LDAP directories

The users of Active Directory, OpenLDAP and other LDAP servers can sign in with the password they have there. Add the
directory in **LDAP directories** in the administration console, then use **Test** to see the account one of its users
would have.

- The first time somebody signs in, the IdP looks for the user name or e-mail in the enabled directories, in order. It
  checks the password there and creates an account with the name, e-mail, phone number and the other attributes of the
  mapping. The password is never stored.
- Each sign-in copies what has changed, the user name included: an account is linked by an identifier that does not
  change (`entryUUID`, or `objectGUID` in Active Directory).
- Members of a group of the directory can be in a group here, and get its roles. Nested groups are not followed.
- The synchronization compares the users that have signed in every few minutes. It disables the ones that are gone,
  which ends their sessions, and enables them again if they come back. It disables nobody when the search finds no users.
- Second factors, passkeys, consents and sessions are the ones of this server. Passwords and personal details are
  changed in the directory.

A local account with the same user name is never linked to the one of a directory: that sign-in is refused, and the log
says why. If a directory does not answer, its users and whoever signs in for the first time have to wait, and the others
are not affected. The users of a deleted directory stay, and an administrator can give them a password here.

### LDAP server

Applications that only speak LDAP can read the users and groups of this server, with
[MinApiLib.Ldap.Server](../../src/MinApiLib.Ldap.Server/README.md). It is read-only and off by default. Turn it on with a
certificate, then create an account for each application in **LDAP server** in the administration console:

```bash
docker run -p 8080:8080 -p 636:636 -v ./certs:/certs:ro \
  -e IdP__Ldap__Enabled=true -e IdP__Ldap__BaseDn=dc=example,dc=com \
  -e IdP__Ldap__Certificate__Path=/certs/ldap.pem -e IdP__Ldap__Certificate__KeyPath=/certs/ldap.key \
  ghcr.io/fernandoescolar/minapilib-oidc-idp
```

| Name | What |
|---|---|
| `cn=<account>,ou=services,<base>` | The accounts of the applications, to bind. They are not in the searches |
| `uid=<user name>,ou=users,<base>` | `inetOrgPerson`: `cn`, `displayName`, `givenName`, `sn`, `mail`, `telephoneNumber`, `title`, `departmentNumber`, `employeeNumber`, `preferredLanguage`, and `memberOf` and `entryUUID` when they are asked for |
| `cn=<group>,ou=groups,<base>` | `groupOfNames`: `cn`, `description`, `member` |

- Disabled users are not there. An e-mail address that is not verified is left out, because LDAP cannot say so and
  applications know people by it.
- Deleting an account ends its access at once, in the connections that are open too.
- Many applications check the password of a user by binding as that user. `IdP__Ldap__AllowUsers` allows it. Wrong
  passwords count for the lockout of the login page. **Users with a second factor cannot bind**, because LDAP has no way to
  ask for it. Prefer OpenID Connect where the application has it: here the application sees the password.

### Storage

Everything is in one database: users, clients, grants, signing keys, data protection keys and events.

| Provider | For | Notes |
|---|---|---|
| `MongoDB` | One or several instances | Refresh tokens and consents are written in batches, at most a second later |
| `PostgreSql` | One or several instances | |
| `Sqlite` | **One instance**, without a database server | Keep the file in a volume |
| `InMemory` | Demos and tests | Everything is lost when the server stops, its signing keys too |

Without `IdP:Storage:Provider`, the IdP uses MongoDB when there is a `ConnectionStrings:Mongo`, PostgreSQL when there is
a `ConnectionStrings:Postgres`, and SQLite otherwise. It creates and updates the tables at startup, so its database user
needs permission to do it. There is no tool to move the data from one database to another.

### Seeding clients

`IdP:Seed` takes the server's models, so a client can come with the deployment. Documents that already exist are not
touched: once the server runs, the administration console is the source of truth. Clients of SAML cannot be seeded: create
them in the console or with the administration API.

```json
{
  "IdP": {
    "Seed": {
      "Clients": [
        {
          "ClientId": "web",
          "ClientName": "My web application",
          "ClientSecrets": [{ "Value": "<base64 of the SHA-256 of the secret>" }],
          "AllowedGrantTypes": ["authorization_code"],
          "RedirectUris": ["https://app.example.com/signin-oidc"],
          "PostLogoutRedirectUris": ["https://app.example.com/signout-callback-oidc"],
          "AllowedScopes": ["openid", "profile", "email", "roles"],
          "AllowOfflineAccess": true
        }
      ],
      "ApiScopes": [{ "Name": "orders.read", "DisplayName": "Read your orders" }]
    }
  }
}
```

Secret values are stored hashed, as the server expects (`echo -n secret | sha256sum | xxd -r -p | base64`). The
administration console generates secrets and shows them once.

### Clients that sign with their own key

With `private_key_jwt` and signed request objects, the client keeps its private key and the IdP only has the public one.
Add it in the *Secrets* tab of the client, as a JSON Web Key (RSA of at least 2048 bits, EC or ML-DSA) or as a certificate in
PEM or Base64, or through the API:

```http
POST /api/admin/clients/web/secrets HTTP/1.1
Content-Type: application/json

{ "type": "JWK", "value": "{\"kty\":\"EC\",\"crv\":\"P-256\",\"x\":\"...\",\"y\":\"...\"}", "description": "2026 key" }
```

The type of a certificate is `X509CertificateBase64`. The IdP does not check the dates of the certificate, only the
expiration of the secret. To rotate a key, add the new one, change the client, and remove the old one. Remove the generated
secret too if the client must not use it.

### Signing keys

The server creates the keys it signs the tokens with, and changes them on its own: the next one is published 14 days before
it signs, the current one signs for 90 days, and then it stays published for another 14 to validate its tokens. The
settings `IdP__SigningKeys__*` change these times. Applications and APIs read the keys at the JWKS endpoint and need no
change.

*Signing keys* in the administration console shows the state and dates of each key, and changes them before their time:

- **Rotate** makes another key sign in a minute. The old one stays published, so nobody notices.
- **Revoke** is for a key that somebody else may have. It is deleted and the tokens it signed stop being valid. The other
  instances of the server follow within a minute. Applications and APIs accept the key until they read the JWKS again,
  so restart the ones that keep it in memory.

Both need an administrator who signed in a short time ago, and are in the audit events. From the administration API:

```http
POST /api/admin/keys/rotate HTTP/1.1
Content-Type: application/json

{ "algorithm": "RS256" }
```

```http
DELETE /api/admin/keys/{kid} HTTP/1.1
```

The certificate of `IdP__DataProtection__Certificate`, which encrypts these keys in the database, does not change on its own.

### Post-quantum signatures

The image can sign with ML-DSA (FIPS 204), which a quantum computer cannot forge. Give the server a second key:

```
IdP__SigningAlgorithms__0=RS256
IdP__SigningAlgorithms__1=ML-DSA-65
```

RS256 is still the default, because many applications do not know ML-DSA yet. The ones that do choose it in the
console: a client for its identity tokens, in *Tokens*, and an API resource for its access tokens. *Signing keys* shows
the keys of each algorithm.

Without any setting, clients can sign with ML-DSA, with an `AKP` JSON Web Key or a certificate, and so can trusted issuers
and the DPoP proofs. With OpenSSL 3.5 or later, this makes a key and the certificate to register:

```bash
openssl req -x509 -newkey ML-DSA-65 -noenc -subj /CN=client -days 365 -keyout client.key -out client.pem
```

**OpenSSL.** The image has the version it needs. Running from source on Linux, the server needs OpenSSL 3.5 or later
(`openssl version`). Without it, it does not start with an ML-DSA algorithm in `IdP__SigningAlgorithms`, and *Signing keys*
says that the library has none. The applications and APIs that validate these tokens need support for ML-DSA too.

**Size of the headers.** The signatures are long, and a request with DPoP carries the token and the proof:

| Algorithm | Access token | DPoP proof |
|---|---|---|
| ML-DSA-44 | 3.4 KB | 5.9 KB |
| ML-DSA-65 | 4.6 KB | 8.3 KB |
| ML-DSA-87 | 6.3 KB | 11.1 KB |

The server accepts 32 KB of headers in total. A reverse proxy in front of it, or of your APIs, can accept less. nginx
refuses a header of more than 8 KB, so ML-DSA-65 with DPoP needs this in its `http` or `server` block:

```nginx
large_client_header_buffers 4 16k;
```

[Post-quantum signatures](../../docs/topics/crypto.md#post-quantum-signatures) has the rest, such as what the OpenID
Connect handler of ASP.NET Core needs.

### The administration API from a script

Create a client with the `client_credentials` grant? No: the API needs a user with the `admin` role. Give a client the
`authorization_code` grant and the `OidcServerApi` scope, sign in as an administrator, and call the API with the
access token:

```http
GET /api/admin/users?q=alice HTTP/1.1
Authorization: Bearer eyJ...
```

The token carries `role: admin` because the `OidcServerApi` scope asks for the `role` claim.

### SCIM provisioning

A provisioning system keeps the users and groups of a directory in sync with this server through SCIM 2.0, at
`<issuer>/scim/v2`, served by [MinApiLib.Scim](../../src/MinApiLib.Scim/README.md). The administration console (*SCIM provisioning*) shows that URL and creates the bearer tokens the
provisioning system authenticates with; a token is shown once, is stored hashed, can expire, and is revoked from the
same page. An access token of this server for the `OidcServerApi` scope issued to an administrator works too.

In Microsoft Entra ID, create an enterprise application, open *Provisioning*, set the *Tenant URL* to
`https://login.example.com/scim/v2` and the *Secret Token* to the token, and *Test Connection*. In Okta, enable SCIM
provisioning on the application with the same URL, *HTTP Header* authentication and the token. Both can then create,
update, deactivate (`active: false`) and delete users, and push groups with their members.

| SCIM | Here |
|---|---|
| `userName` | The user name (unique, case-insensitive). Entra ID sends the UPN |
| `externalId` | Kept on the user and the group, and filterable |
| `name.givenName`, `name.familyName`, `emails`, `phoneNumbers`, `active` | First name, last name, e-mail (confirmed, since the directory is authoritative), phone number, enabled. Deactivating a user ends its sessions |
| `title`, `nickName`, `profileUrl`, `userType`, `preferredLanguage`, `locale`, `timezone`, `photos` | Free attributes of the user, so they are claims: `title`, `nickname`, `profile`, `userType`, `preferredLanguage`, `locale`, `zoneinfo`, `picture` |
| Enterprise extension: `department`, `employeeNumber`, `costCenter`, `organization`, `division`, `manager` | Free attributes with the same names |
| `password` | Sets the password (never returned) |
| `roles` | The user's roles, which must exist here; absent, the roles are left alone |
| `groups` | Read-only on the user. Membership is written through `/Groups` (`members`) |
| Group `displayName`, `externalId`, `members` | The group's name, external id and members |

A SCIM token cannot manage administrators: what would create, change or delete one, or a group that gives the `admin`
role, answers 403. Leave them out of the provisioning, or set `IdP__Scim__AllowAdministrators`.

Filters support `eq`, `ne`, `co`, `sw`, `ew`, `pr`, `gt`, `ge`, `lt`, `le`, `and`, `or`, `not` and value paths such as
`emails[type eq "work"].value`; `members eq "<user id>"` finds a user's groups. Lists return at most 200 resources.
Bulk operations and ETags are not supported, and `ServiceProviderConfig` says so.

```http
GET /scim/v2/Users?filter=userName%20eq%20%22alice%40example.com%22 HTTP/1.1
Authorization: Bearer scim_...
```

## Running from source

Requirements: .NET SDK 11 and Node.js 20.19 or later. With Docker, [Aspire](https://aspire.dev) starts the
database, Redis and the IdP together, from the `apps/` folder:

```bash
dotnet run apphost.cs
```

[apphost.cs](../apphost.cs) is a single-file program: it starts MongoDB and Redis in containers, the IdP on them once
they are up (`-- --storage PostgreSql`, `Sqlite` or `InMemory` chooses another database), and prints the URL of the Aspire dashboard, with the IdP's logs and traces. Ctrl+C stops them all; the
database stays in the `minapilib-oidc-idp-mongodb` Docker volume (`docker volume rm minapilib-oidc-idp-mongodb`
starts it again from scratch).

Or on its own, with a SQLite file in `apps/IdP/data`, from the repository root:

```bash
dotnet run --project apps/IdP
```

Either way the `Development` environment sets the administrator password to `admin123`
([appsettings.Development.json](appsettings.Development.json)) and the server listens on https://localhost:5100. The
build installs the frontend's packages and builds it when its sources change; while working on the pages, run
`npm run watch` in [ClientApp/](ClientApp) and reload.

### Layout

| Folder | Contents |
|---|---|
| [Program.cs](Program.cs), [IdPOptions.cs](IdPOptions.cs) | The host and its configuration |
| [../IdP.Data](../IdP.Data) | The models (users, roles, groups, SCIM tokens, events, external providers, data protection keys) and the interfaces of the database |
| [../IdP.Data.MongoDB](../IdP.Data.MongoDB), [../IdP.Data.EntityFramework](../IdP.Data.EntityFramework) | Their implementations. The second has the SQLite and PostgreSQL migrations |
| [Startup/](Startup) | The choice of the database, and the first data: the `admin` role, the administrator, the standard resources and `IdP:Seed` |
| [Identity/](Identity) | What the identity provider adds to [MinApiLib.Oidc.Identity](../../src/MinApiLib.Oidc.Identity/README.md) and the Identity stores: the profile service (names, group roles, groups, attributes), sign-in (`amr`, `acr`, `idp`), the second-factor and passkey state of a sign-in, the account e-mails, and the manager that registers an OpenID Connect handler for each external provider at run time |
| [Directories/](Directories) | The sign-in and the synchronization of the users of the LDAP directories, with [MinApiLib.Ldap](../../src/MinApiLib.Ldap/README.md) |
| [Ldap/](Ldap) | The users and groups in the LDAP server of [MinApiLib.Ldap.Server](../../src/MinApiLib.Ldap.Server/README.md), its accounts and its certificate |
| [Auditing/](Auditing) | The audit events of the identity provider, and the event sink that writes them and the server's events to the database |
| [Saml/](Saml) | The sign-in, the logout and the certificates of the SAML applications, with the messages of [MinApiLib.Saml](../../src/MinApiLib.Saml/README.md) |
| [Scim/](Scim) | The SCIM providers of [MinApiLib.Scim](../../src/MinApiLib.Scim/README.md): the users and groups as SCIM resources, and the SCIM token authenticator |
| [Infrastructure/](Infrastructure) | The page renderer, the API authentication filter (cookie + antiforgery header, or local API bearer token), e-mail |
| [Features/](Features) | The endpoints, one folder each (below), and the few types several of them share |
| `Features/<Area>/` | The pages of the sign-in flow: [SignIn](Features/SignIn) (login, second factor, passkeys, external providers, logout), [Registration](Features/Registration) (with e-mail verification), [PasswordReset](Features/PasswordReset), [Saml](Features/Saml) (the endpoints that the applications of SAML use), [Authorization](Features/Authorization) (consent, device verification) and [Site](Features/Site) (home, error, and the shells of the two consoles) |
| [Features/Account/](Features/Account) | The JSON API of the account console (`/api/account`) |
| `Features/<Resource>/` | The administration API (`/api/admin`): [Clients](Features/Clients), [IdentityResources](Features/IdentityResources), [ApiScopes](Features/ApiScopes), [ApiResources](Features/ApiResources), [Users](Features/Users), [Roles](Features/Roles), [Groups](Features/Groups), [Grants](Features/Grants), [Keys](Features/Keys), [Events](Features/Events), [IdentityProviders](Features/IdentityProviders), [Directories](Features/Directories), [LdapAccounts](Features/LdapAccounts), [TrustedIssuers](Features/TrustedIssuers), [ScimTokens](Features/ScimTokens), [SamlCertificates](Features/SamlCertificates), [Dashboard](Features/Dashboard) |
| [ClientApp/](ClientApp) | The React frontend: `src/flow` (the sign-in pages), `src/account` (the account console), `src/admin` (the administration console), `src/components/ui.tsx` (the UI kit), `src/api.ts` (the JSON client) |

Every endpoint, page or JSON API, is a vertical slice over [MinApiLib](https://github.com/fernandoescolar/MinApiLib):
a folder `Features/<Area>/<VerbNoun>/` with its `Handler.cs` (route, contract and logic), `Request.cs` (input, and
the FluentValidation validator of a JSON API) and, for a JSON API, `Response.cs`, in the namespace
`IdP.Features.<VerbNoun>`. A page and its form are two slices, `Get<Name>Page` and `Post<Name>Form`; what both
render is in the area folder (`RegisterView`, `ConsentView`...). Slices don't use each other's types: what several of
them need is in the namespace `IdP.Features`, in the area folder when only that area uses it, or directly in
[Features/](Features). The folders outside `Features` don't use the features, and only
`Startup` knows which databases there are; a test checks these rules.

Every page is the same HTML: `<div id="app" app-id="login" app-model="...">` plus the script of the build. The
sign-in pages are plain forms that post to the backend, so redirects, antiforgery and the authorize request's
`returnUrl` work as in any server-rendered application; the consoles are client-side applications over the JSON APIs.

### Docker image

The image is built from the repository root, because the project references the libraries in `src/`:

```bash
docker build -f apps/IdP/Dockerfile -t minapilib-oidc-idp .
```

[docker.yml](../../.github/workflows/docker.yml) publishes it to `ghcr.io/fernandoescolar/minapilib-oidc-idp` on
every push to `main` (`latest`, `sha-<commit>`) and on every `X.Y.Z` tag (`X.Y.Z`, `X.Y`), for `linux/amd64` and
`linux/arm64`. The container listens on port 8080, runs as a non-root user and answers `GET /health`.

## Limitations

- The passwords are not checked against lists of leaked ones, and users are not told by e-mail when their password or
  second factor changes.
- The limit of requests by address is of each instance.
- One realm per deployment: one issuer, one set of users and clients. Run one container per tenant.
- External providers speak OpenID Connect. SAML and plain OAuth 2.0 providers are not supported: SAML is only for
  applications.
- SAML has no artifact binding, SOAP or SAML 1.1.
- The external providers of another instance are picked up within a minute, when the manager re-reads the database.
