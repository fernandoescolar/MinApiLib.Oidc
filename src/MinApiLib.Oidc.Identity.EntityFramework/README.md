# MinApiLib.Oidc.Identity.EntityFramework

ASP.NET Core Identity stores on Entity Framework Core for the users and roles of
[MinApiLib.Oidc.Identity](../MinApiLib.Oidc.Identity/README.md): password hash, e-mail and phone, security stamp,
lockout, two-factor, the TOTP secret, recovery codes, passkeys, external logins, roles and claims.

The models are the ones of [MinApiLib.Oidc.Identity.MongoDB](../MinApiLib.Oidc.Identity.MongoDB/README.md), so an
application can offer both databases with the same user class. If you only need a relational database and its standard
Identity schema, use `Microsoft.AspNetCore.Identity.EntityFrameworkCore`. It targets `net10.0` and `net11.0`, and is
tested on SQLite and PostgreSQL.

## Usage

```csharp
public sealed class AppUser : OidcIdentityUser
{
    public string? Department { get; set; }
}

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ConfigureOidcIdentity<AppUser, OidcIdentityRole>(tablePrefix: "");
}

builder.Services.AddDbContextFactory<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddIdentityCore<AppUser>()
    .AddRoles<OidcIdentityRole>()
    .AddEntityFrameworkStores<AppUser, OidcIdentityRole, AppDbContext>()
    .AddDefaultTokenProviders();
```

Register the context with a factory: the stores create a short-lived context for each operation. The package has no
migrations; create them in your project with `dotnet ef migrations add`.

`AuthenticatorKeyProtectionPurpose` is the Data Protection purpose of the TOTP secrets. Changing it makes the stored
secrets unreadable.

## What it stores, and how

- **Tables:** `Users`, `Roles`, `UserLogins`, `UserPasskeys` and `UserClaims`. Role names and recovery codes are lists
  in a column of the user.
- **Updates are optimistic.** `UpdateAsync` fails with `ConcurrencyFailure` when the user changed since it was read. A
  duplicate user name or e-mail address fails with `DuplicateUserName`.
- **Secrets are not stored in clear.** The TOTP secret is protected with ASP.NET Core Data Protection, and recovery
  codes are stored as SHA-256 hashes.
- **Users keep role names.** Renaming a role does not rename it in the users.

Role claims (`IRoleClaimStore`) are not supported yet.

## Tests

`tests/MinApiLib.Oidc.Identity.EntityFramework.Tests` runs the stores through `UserManager` and `RoleManager` on
SQLite files and on a PostgreSQL that [Testcontainers](https://dotnet.testcontainers.org/) starts in Docker.
