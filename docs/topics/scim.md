[[go back to index]](../index.md#documentation-structure)

# User provisioning with SCIM

OpenID Connect signs users in, but it does not create them. Organizations that keep their users in Microsoft Entra ID,
Okta or another directory want those users, and their groups, created, updated, deactivated and deleted in your
identity server as they change there. That is what SCIM 2.0 ([RFC 7643](https://www.rfc-editor.org/rfc/rfc7643),
[RFC 7644](https://www.rfc-editor.org/rfc/rfc7644)) is for: the directory calls a REST API of yours with the changes.

[MinApiLib.Scim](../../src/MinApiLib.Scim/README.md) is that API for ASP.NET Core, over your own store. It does not
depend on `MinApiLib.Oidc.Server`: the server issues tokens for the users, whatever put them in the store.

```csharp
builder.Services.AddScim(options => options.BaseUrl = _ => ValueTask.FromResult("https://login.example.com/scim/v2"))
    .AddUserProvider<MyUsers>()
    .AddGroupProvider<MyGroups>()
    .AddAuthenticator<MyTokens>();

app.MapScim();
```

You write three classes:

- **Two providers**, `IScimUserProvider` and `IScimGroupProvider`, which search, get, create, replace and delete
  resources in the SCIM JSON shape. The package parses filters, applies `PATCH` operations and projects the requested
  attributes; [MinApiLib.Scim.MongoDB](../../src/MinApiLib.Scim.MongoDB/README.md) turns filters into MongoDB queries,
  and [MinApiLib.Scim.EntityFramework](../../src/MinApiLib.Scim.EntityFramework/README.md) into LINQ.
- **An authenticator**, `IScimAuthenticator`, which checks the token the directory sends. Directories authenticate
  with a long-lived bearer token that you create for them; store it hashed.

Users provisioned this way still sign in through your server: the attributes the directory sends become claims of
the user through your `IProfileService`, and a user the directory deactivates should stop being active
(`IsActiveAsync`) so that their sessions and refresh tokens end.

Things to know:

- Bulk operations and ETags are not supported, and `ServiceProviderConfig` says so. Without ETags, two `PATCH`
  requests to the same resource at once both apply, and the last one wins.
- Directories differ in what they send: capitalized operations, `"True"` as a string, values without a path. The
  package accepts the forms that Entra ID and Okta use.

[`apps/IdP`](../../apps/IdP/README.md) is a complete example: its `Scim` folder has the providers over MongoDB or a relational database, and the
administration console creates and revokes the SCIM tokens.
