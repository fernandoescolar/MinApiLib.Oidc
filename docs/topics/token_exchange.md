[[go back to index]](../index.md#documentation-structure)

# Token Exchange

[RFC 8693](https://www.rfc-editor.org/rfc/rfc8693) defines a grant type for the token endpoint,
`urn:ietf:params:oauth:grant-type:token-exchange`, with which a client presents a token it holds (the *subject token*)
and gets a new access token for the same subject, with the scopes and audience the client is allowed. It replaces the
*poor man's delegation* of forwarding the token you received: a middle tier API that was called with a user's token
gets its own token to call a back end API on behalf of that user, with the back end's scope and audience, and with a
record of who acted.

The grant is built in. A client uses it when it lists `GrantTypes.TokenExchange` in its `AllowedGrantTypes`:

```csharp
new Client
{
    ClientId = "api1",
    ClientSecrets = { new Secret("secret".Sha256()) },

    AllowedGrantTypes = GrantTypes.TokenExchange,

    AllowedScopes = { "api2" }
};
```

The client must authenticate (`RequireClientSecret` cannot be `false`): the server trusts it with the tokens of other
parties, so it is the trust boundary of the exchange.

## Impersonation and delegation

Without an `actor_token`, the request is an **impersonation** (RFC 8693 section 1.1): the issued token has the `sub`
of the subject token and the `client_id` of the requesting client, and nothing says the exchange happened.

```http
POST /connect/token HTTP/1.1
Host: login.example.com
Content-Type: application/x-www-form-urlencoded
Authorization: Basic YXBpMTpzZWNyZXQ=

grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Atoken-exchange
&subject_token=eyJhbGciOiJSUzI1NiIs...
&subject_token_type=urn%3Aietf%3Aparams%3Aoauth%3Atoken-type%3Aaccess_token
&scope=api2
```

```http
HTTP/1.1 200 OK
Content-Type: application/json
Cache-Control: no-store, no-cache, max-age=0
Pragma: no-cache

{
  "access_token": "eyJhbGciOiJSUzI1NiIsImtpZCI6IjhDNUM0RjJB…",
  "issued_token_type": "urn:ietf:params:oauth:token-type:access_token",
  "token_type": "Bearer",
  "expires_in": 3600,
  "scope": "api2"
}
```

With an `actor_token`, the request is a **delegation**: the issued token also carries an `act` claim (RFC 8693
section 4.1) that identifies the actor by the `sub` and `client_id` of the actor token. When the subject token was
itself the result of a delegation, its `act` claim is nested in the new one, so the chain of actors is kept:

```json
{
  "iss": "https://login.example.com",
  "sub": "818727",
  "client_id": "api2",
  "aud": "api3",
  "scope": ["api3"],
  "act": {
    "client_id": "api2",
    "act": {
      "client_id": "api1"
    }
  }
}
```

The requesting client sends its own access token as the actor token, typically one it got with client credentials.
`TokenExchangeOptions.RequireActorToken` refuses impersonation and requires an actor token in every request.

A subject token can carry a `may_act` claim (RFC 8693 section 4.4) that names who may act for its subject, for
example `{"client_id": "api1"}`. The server then issues a token only when every member of `may_act` matches a claim of
the actor: the actor token or, without one, the requesting client's `client_id`. Add the claim through your
`IProfileService` when you issue the subject token.

## Which tokens are accepted

The subject and actor tokens must have been issued by this server; it validates them as the
[introspection endpoint](../endpoints/introspection.md) would, including the `IProfileService.IsActiveAsync` check for
the user. `subject_token_type` and `actor_token_type` say how:

| Type | Validated as |
|---|---|
| `urn:ietf:params:oauth:token-type:access_token` | An access token: a JWT with the `at+jwt` type, or a reference token |
| `urn:ietf:params:oauth:token-type:jwt` | A JWT access token |
| `urn:ietf:params:oauth:token-type:id_token` | An identity token; its audience names the client it was issued to. Subject tokens only |

`TokenExchangeOptions.SubjectTokenTypes` and `ActorTokenTypes` narrow the lists. Refresh tokens are not accepted.

The subject of the issued token is the subject of the subject token, with its `auth_time`, `idp`, `amr` and `acr`
claims; the claims about the token itself (`iss`, `aud`, `exp`, `scope`, `client_id`, `cnf`, …) are not carried
over. The user claims of the requested scopes come from the `IProfileService`, as with any other grant, and the
issued token keeps the `sid` of the subject token. A subject token without `sub` (a client credentials token) gives a
token without `sub` for the requesting client; identity scopes cannot be requested with it.

## Scopes, audience and resource

`scope` works as with client credentials: the scopes must be allowed for the requesting client, and without the
parameter the client gets all its allowed scopes. The subject token's own scopes play no part. `offline_access` is
refused: the exchange issues access tokens only, never refresh tokens, so a delegated token cannot outlive the
subject token's lifetime by more than one access token lifetime.

`audience` names the API resources the token is for, and can be repeated. Each value must be the name of an API
resource of the requested scopes, otherwise the response is `invalid_target`; the token's `aud` is limited to the
named resources. `resource` ([RFC 8707](https://www.rfc-editor.org/rfc/rfc8707)) is accepted as well, with the same
rules as for client credentials. `requested_token_type` may name an access token, the only type issued.

A DPoP proof on the request binds the issued token to its key, as for any other grant (see
[proof of possession](pop.md#dpop)); a binding of the subject token is not carried over.

## Options

`OidcServerOptions.TokenExchange` (`TokenExchangeOptions`):

* `Enabled`
  : Enables the grant and lists it in the discovery document. Defaults to `true`. A client still needs the grant type
    in its `AllowedGrantTypes`.
* `SubjectTokenTypes`, `ActorTokenTypes`
  : The accepted `subject_token_type` and `actor_token_type` values.
* `RequireActorToken`
  : Requires an `actor_token` in every request, so that only delegation is possible. Defaults to `false`.

## Errors

| Error | When |
|---|---|
| `unauthorized_client` | The client does not list the grant type in `AllowedGrantTypes` |
| `unsupported_grant_type` | `TokenExchangeOptions.Enabled` is `false` |
| `invalid_request` | `subject_token` or `subject_token_type` is missing, a token type is not supported, `actor_token` and `actor_token_type` do not come together, or `requested_token_type` is not an access token |
| `invalid_grant` | The subject or actor token is not valid, the user is not active, the actor token identifies nobody, or `may_act` does not allow the actor |
| `invalid_scope` | A scope is not allowed, `offline_access` was requested, or identity scopes were requested for a subject token without `sub` |
| `invalid_target` | An `audience` or `resource` value does not match an API resource of the requested scopes |

The validated parameters are in `ValidatedTokenRequest.TokenExchange`, where a
[custom token request validator](custom_token_request_validation.md) can read the subject and actor token claims and
change the result. For a scenario the grant does not cover, such as accepting tokens of another issuer, write an
[extension grant](extension_grants.md) instead.

[[go back to index]](../index.md#documentation-structure)
