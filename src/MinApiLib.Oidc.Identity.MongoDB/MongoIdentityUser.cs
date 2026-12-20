// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// A user, as stored in MongoDB: everything ASP.NET Core Identity keeps about it, in one document. Use it as it is or
/// derive from it to add fields; the collection then holds the derived type.
/// </summary>
[BsonIgnoreExtraElements(Inherited = true)]
public class MongoIdentityUser
{
    /// <summary>
    /// The user id: a new GUID without dashes by default.
    /// </summary>
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// The user name.
    /// </summary>
    public string UserName { get; set; } = default!;

    /// <summary>
    /// The user name as normalized by the <see cref="UserManager{TUser}"/>, for case-insensitive lookups.
    /// </summary>
    public string NormalizedUserName { get; set; } = default!;

    /// <summary>
    /// The e-mail address.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// The e-mail address as normalized by the <see cref="UserManager{TUser}"/>.
    /// </summary>
    public string? NormalizedEmail { get; set; }

    /// <summary>
    /// Whether the user confirmed the e-mail address.
    /// </summary>
    public bool EmailConfirmed { get; set; }

    /// <summary>
    /// The phone number.
    /// </summary>
    public string? PhoneNumber { get; set; }

    /// <summary>
    /// Whether the user confirmed the phone number.
    /// </summary>
    public bool PhoneNumberConfirmed { get; set; }

    /// <summary>
    /// The password hash, or <see langword="null"/> for a user without a password.
    /// </summary>
    public string? PasswordHash { get; set; }

    /// <summary>
    /// Changes when the credentials change (password, authenticator, e-mail, logins), which ends the user's sessions.
    /// </summary>
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// Changes on every update, for optimistic concurrency.
    /// </summary>
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// Whether failed sign-ins can lock the user out.
    /// </summary>
    public bool LockoutEnabled { get; set; } = true;

    /// <summary>
    /// When the lockout ends, or <see langword="null"/> when the user is not locked out.
    /// </summary>
    public DateTimeOffset? LockoutEnd { get; set; }

    /// <summary>
    /// The failed sign-ins since the last good one.
    /// </summary>
    public int AccessFailedCount { get; set; }

    /// <summary>
    /// Whether the user signs in with a second factor.
    /// </summary>
    public bool TwoFactorEnabled { get; set; }

    /// <summary>
    /// The TOTP secret, protected with ASP.NET Core Data Protection.
    /// </summary>
    public string? AuthenticatorKey { get; set; }

    /// <summary>
    /// The SHA-256 hashes of the unused recovery codes.
    /// </summary>
    public List<string> RecoveryCodes { get; set; } = [];

    /// <summary>
    /// The passkeys.
    /// </summary>
    public List<MongoUserPasskey> Passkeys { get; set; } = [];

    /// <summary>
    /// The external logins.
    /// </summary>
    public List<MongoUserLogin> Logins { get; set; } = [];

    /// <summary>
    /// The names of the roles.
    /// </summary>
    public List<string> Roles { get; set; } = [];

    /// <summary>
    /// The claims.
    /// </summary>
    public List<MongoUserClaim> Claims { get; set; } = [];

    /// <summary>
    /// When the user was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the user last changed.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
