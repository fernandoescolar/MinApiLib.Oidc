# MinApiLib.Oidc.Identity

ASP.NET Core Identity for [MinApiLib.Oidc.Server](../MinApiLib.Oidc.Server/README.md): the users' claims in the
tokens, sessions that end when the user changes a credential, and the resource owner password grant. It only uses
`UserManager<TUser>`, so it works with any Identity store:
[MinApiLib.Oidc.Identity.MongoDB](../MinApiLib.Oidc.Identity.MongoDB/README.md),
[MinApiLib.Oidc.Identity.EntityFramework](../MinApiLib.Oidc.Identity.EntityFramework/README.md), Microsoft's or your
own. The first two store the models of this package, `OidcIdentityUser` and `OidcIdentityRole`. It targets `net10.0` and
`net11.0`.

## Usage

```csharp
builder.Services.AddIdentityCore<AppUser>()
    .AddMongoStores<AppUser, OidcIdentityRole>(options => options.DatabaseName = "login");

builder.Services.AddOidcServer()
    .AddAspNetIdentity<AppUser>();
```

The login page checks the credentials with `UserManager<TUser>` and starts the server's session with
`IdentitySessionUserFactory<TUser>`:

```csharp
var session = await sessions.CreateAsync(user, authenticationMethods: ["pwd"]);
await http.SignInAsync(session);
```

## What it registers

- **`IdentityProfileService<TUser>`**, the server's `IProfileService`. The claims are `sub`, `preferred_username`
  and `name`, plus whatever the store supports: `email` and `email_verified`, `phone_number` and
  `phone_number_verified`, one `role` per role, and the user's claims. A user is active unless it is locked out.
  Derive from it to change the display name (`GetDisplayNameAsync`), the roles (`GetRolesAsync`), the claims
  (`GetClaimsAsync`) or what active means (`IsUserActiveAsync`), and register it with
  `AddAspNetIdentity<TUser, TProfileService>()`. The tokens, the session check and the password grant all use it, so
  they agree.
- **`IdentitySessionUserFactory<TUser>`** creates the session: `sub`, the display name, `preferred_username`,
  `email`, `amr`, `idp`, `acr` when given, and the user's security stamp.
- **`IdentitySessionValidator<TUser>`** checks the server's session cookie: it is rejected when the user is gone, not
  active, or has a new security stamp. ASP.NET Core Identity renews the stamp when the password, the authenticator,
  the e-mail address or the external logins change, so those changes end the user's other sessions. The request that
  makes the change keeps its own session with `HttpContext.RefreshIdentitySessionAsync<TUser>()`, and a request that
  signs out everywhere calls `HttpContext.SkipIdentitySessionRefresh()` first.
- **`IdentityResourceOwnerPasswordValidator<TUser>`**, for clients that still use the password grant
  (`Client.AllowResourceOwnerPasswordFlow`). Failed passwords count towards the lockout, and users that are locked
  out, not active or have two-factor authentication get `invalid_grant`: the grant cannot ask for the second factor.

- **`IdentityJwtBearerSubjectResolver<TUser>`**, for the [JWT bearer grant](../../docs/topics/jwt_bearer_grant.md): finds
  the user a JWT of a trusted issuer is about, by external login, id or user name, as the issuer says.

| Option | Default | |
|---|---|---|
| `ValidateSessionCookie` | `true` | Checks the session cookie against the user |
| `SecurityStampValidationInterval` | zero | How often to check it. Zero is every request: disabling a user ends its sessions at once, at the cost of reading the user on each request |

## Tests

`tests/MinApiLib.Oidc.Identity.Tests` runs a server in memory, with an in-memory Identity store, and checks the
claims, the session and the password grant through HTTP.
