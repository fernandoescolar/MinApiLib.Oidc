# MinApiLib.Oidc.Identity.MongoDB

ASP.NET Core Identity stores on MongoDB. Each user is one document with everything Identity keeps about it:
password hash, e-mail and phone, security stamp, lockout, two-factor, the TOTP secret, recovery codes, passkeys,
external logins, roles and claims.

The package has nothing of OpenID Connect: it is a plain Identity store. Pair it with
[MinApiLib.Oidc.Identity](../MinApiLib.Oidc.Identity/README.md) to issue those users' claims from
MinApiLib.Oidc.Server. It uses the official [MongoDB C# driver](https://www.mongodb.com/docs/drivers/csharp/)
(Apache-2.0) and targets `net10.0` and `net11.0`.

## Usage

With the models as they are:

```csharp
builder.Services.AddIdentityCore<MongoIdentityUser>()
    .AddRoles<MongoIdentityRole>()
    .AddMongoStores<MongoIdentityUser, MongoIdentityRole>(options =>
    {
        options.ConnectionString = builder.Configuration.GetConnectionString("Mongo");
        options.DatabaseName = "login";
    })
    .AddDefaultTokenProviders();
```

With models of your own, derived from the base ones:

```csharp
public sealed class AppUser : MongoIdentityUser
{
    public string? FirstName { get; set; }
    public string? Department { get; set; }
}

builder.Services.AddIdentityCore<AppUser>()
    .AddRoles<MongoIdentityRole>()
    .AddMongoStores<AppUser, MongoIdentityRole>(options => options.DatabaseName = "login");
```

The collection holds the derived type, with its fields next to Identity's, and no type discriminator. To change how
the store does something, derive from `MongoUserStore<TUser, TRole>` or `MongoRoleStore<TRole>`: every member is
virtual. `MongoIdentityCollections<TUser, TRole>` gives the collections, for queries of your own.

| Option | Default | |
|---|---|---|
| `ConnectionString` | | Leave it empty to use an `IMongoClient` registered by the host |
| `DatabaseName` | `identity` | |
| `UsersCollection`, `RolesCollection` | `users`, `roles` | |
| `AuthenticatorKeyProtectionPurpose` | `MinApiLib.Oidc.Identity.MongoDB.AuthenticatorKey` | The Data Protection purpose of the TOTP secrets. Changing it makes the stored secrets unreadable |
| `CreateIndexes` | `true` | Creates the indexes when the host starts |

## What it stores, and how

- **Updates are optimistic.** `UpdateAsync` writes the whole document back only if its `ConcurrencyStamp` is the one
  that was read; otherwise it fails with `ConcurrencyFailure`, and the caller reloads the user. A duplicate user name
  or e-mail address fails with `DuplicateUserName`.
- **Secrets are not stored in clear.** The TOTP secret is protected with ASP.NET Core Data Protection, so the key
  ring must be shared by every instance and kept across deployments. Recovery codes are stored as SHA-256 hashes and
  each one works once.
- **Users keep role names.** `AddToRoleAsync` finds the role by its normalized name in the roles collection and adds
  its name to the user. Renaming a role does not rename it in the users.
- **Passkeys** (`IUserPasskeyStore`, .NET 10) are found by credential id. Updating one keeps the name the user gave it.
- **Indexes:** unique normalized user names, unique normalized e-mail addresses (only for users that have one),
  external logins, passkey credentials, the users' roles, and unique normalized role names.
- `UserManager.Users` and `RoleManager.Roles` are LINQ queries over the collections.

Role claims (`IRoleClaimStore`) are not supported yet.

## Tests

`tests/MinApiLib.Oidc.Identity.MongoDB.Tests` runs the stores through `UserManager` and `RoleManager` against a real
MongoDB, which [Testcontainers](https://dotnet.testcontainers.org/) starts in Docker (`mongo:8.0`).
