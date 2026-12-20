[[go back to index]](../index.md#documentation-structure)

# JWT Bearer Grant

[RFC 7523](https://www.rfc-editor.org/rfc/rfc7523) section 2.1 defines a grant type for the token endpoint,
`urn:ietf:params:oauth:grant-type:jwt-bearer`, with which a client presents a JWT of an issuer that the server trusts
and gets an access token for the user that the JWT names. No user interaction is involved: use it for a partner or an
internal system that has already authenticated the user with its own token service.

The grant is off by default. Trusting an issuer turns it on:

```csharp
builder.Services.AddOidcServer()
    .AddInMemoryTrustedIssuers(
    [
        new TrustedIssuer
        {
            Issuer = "https://login.partner.example",
            JwksUri = "https://login.partner.example/.well-known/jwks.json",
            AllowedClients = { "partner" },
            AllowedScopes = { "orders.read" }
        }
    ]);
```

The client needs the grant type, and must authenticate (`RequireClientSecret` cannot be `false`):

```csharp
new Client
{
    ClientId = "partner",
    ClientSecrets = { new Secret("secret".Sha256()) },
    AllowedGrantTypes = GrantTypes.JwtBearer,
    AllowedScopes = { "orders.read" }
};
```

```http
POST /connect/token HTTP/1.1
Host: login.example.com
Content-Type: application/x-www-form-urlencoded
Authorization: Basic cGFydG5lcjpzZWNyZXQ=

grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer
&assertion=eyJhbGciOiJFUzI1NiIsImtpZCI6...
&scope=orders.read
```

**Trusting an issuer lets it act as any user its JWTs name**, within the clients and scopes you allow. Limit both.

## What the assertion needs

* `iss`: a trusted issuer that is enabled, compared exactly.
* `sub`: the user, see [below](#which-user).
* `aud`: the issuer identifier of this server or its token endpoint URL.
* `exp`: at most `MaximumAssertionLifetime` ahead.
* `jti`: accepted once. With several instances of the server, use a shared replay cache such as
  [MinApiLib.Oidc.Redis](../../src/MinApiLib.Oidc.Redis/README.md).
* A signature with an asymmetric key of the issuer. Its keys come from `JsonWebKeySet` or, without one, from `JwksUri`,
  over HTTPS. Published keys are cached for an hour and read again, at most once a minute, when an unknown key signs.

The response has an access token only: no refresh token (`offline_access` is refused) and no identity token. Its
claims come from your `IProfileService`, not from the assertion; `idp` is the issuer.

## Which user

`TrustedIssuer.SubjectType` says what `sub` is:

| Value | The user is found by |
|---|---|
| `SubjectId` (default) | The subject id in this server |
| `UserName` | The user name |
| `ExternalLogin` | An external login with the provider `ExternalLoginProvider` and `sub` as the key |

The last two need a user store: `AddAspNetIdentity<TUser>()` of `MinApiLib.Oidc.Identity` finds them with the
`UserManager`. Otherwise implement `IJwtBearerSubjectResolver` and register it with `AddJwtBearerSubjectResolver<T>()`.
There is no e-mail option on purpose: addresses can be repeated or unverified, so an issuer could reach the account of
somebody else. `IProfileService.IsActiveAsync` must accept the user.

## Options

`OidcServerOptions.JwtBearerGrant` (`JwtBearerGrantOptions`):

* `Enabled`
  : Enables the grant and lists it in the discovery document. Defaults to `false`; `AddInMemoryTrustedIssuers()` and
    `AddTrustedIssuerStore<T>()` set it. While it is disabled, an [extension grant](extension_grants.md) that you
    registered for the same grant type handles it.
* `MaximumAssertionLifetime`
  : Defaults to one hour.
* `RequireJwtId`
  : Refuses assertions without `jti`. Defaults to `true`.
* `ClockSkew`
  : Defaults to one minute.

`AddMongoStores()` and `AddEntityFrameworkStores()` register a store in the `trustedIssuers` collection or table; set `Enabled` to use it.

## Errors

| Error | When |
|---|---|
| `unauthorized_client` | The client does not list the grant type in `AllowedGrantTypes` |
| `invalid_request` | `assertion` is missing |
| `invalid_grant` | The assertion is not valid, the issuer is not trusted or not for this client, or the user is unknown or not active. The log has the reason |
| `invalid_scope` | A scope is not allowed for the client or for the issuer, or `offline_access` was requested |

[[go back to index]](../index.md#documentation-structure)
