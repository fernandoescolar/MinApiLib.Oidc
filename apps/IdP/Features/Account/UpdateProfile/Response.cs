// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateProfile;

/// <summary>The saved profile. A new e-mail is pending until the user follows the link sent to it.</summary>
public sealed record Response(ResponseProfile Profile, bool EmailChangePending, string? PendingEmail);

public sealed record ResponseProfile(
    string Id, string UserName, string? Email, bool EmailConfirmed, string? FirstName, string? LastName, string? PhoneNumber,
    IReadOnlyList<string> Roles, IReadOnlyList<string> Groups, bool HasPassword, string? Directory, bool TwoFactorEnabled, int RecoveryCodesLeft,
    IReadOnlyList<ResponsePasskey> Passkeys, IReadOnlyList<ResponseLogin> Logins, DateTime CreatedAt, DateTime? LastSignInAt,
    IReadOnlyDictionary<string, string> Attributes, IReadOnlyList<string> EditableAttributes)
{
    /// <summary>The user as it sees itself: the roles include the ones of its groups, and the groups are their names.</summary>
    public static async Task<ResponseProfile> FromAsync(IdPUser user, IIdPDatabase db, UserManager<IdPUser> users, IReadOnlyList<string> editableAttributes, CancellationToken cancellationToken)
    {
        var groups = await db.GroupsOfAsync(user, cancellationToken);
        return new ResponseProfile(
            user.Id, user.UserName, user.Email, user.EmailConfirmed, user.FirstName, user.LastName, user.PhoneNumber,
            user.EffectiveRoles(groups),
            groups.Select(g => g.Name).Order(StringComparer.OrdinalIgnoreCase).ToList(),
            user.PasswordHash != null, user.Directory, user.TwoFactorEnabled, await users.CountRecoveryCodesAsync(user),
            user.Passkeys.Select(p => new ResponsePasskey(Base64Url.EncodeToString(p.CredentialId), p.Name, p.CreatedAt, p.IsBackedUp, p.IsUserVerified)).ToList(),
            user.Logins.Select(l => new ResponseLogin(l.LoginProvider, l.ProviderDisplayName, l.ProviderKey, l.LinkedAt)).ToList(),
            user.CreatedAt, user.LastSignInAt, user.Attributes, editableAttributes);
    }
}

public sealed record ResponsePasskey(string Id, string? Name, DateTimeOffset CreatedAt, bool Synced, bool UserVerified);

public sealed record ResponseLogin(string Provider, string? DisplayName, string ProviderKey, DateTime LinkedAt);
