// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateUser;

public sealed record Response(string Id, string UserName, string? Email, bool EmailConfirmed, string? FirstName, string? LastName, string? PhoneNumber, bool PhoneNumberConfirmed,
    bool Enabled, DateTimeOffset? LockoutEnd, int AccessFailedCount, bool TwoFactorEnabled, int RecoveryCodesLeft, bool HasPassword, string? Directory,
    IReadOnlyList<string> Roles, IReadOnlyList<string> EffectiveRoles, IReadOnlyList<ResponseGroup> Groups, IReadOnlyList<OidcUserClaim> Claims, IReadOnlyDictionary<string, string> Attributes,
    IReadOnlyList<ResponsePasskey> Passkeys, IReadOnlyList<ResponseLogin> Logins, DateTime CreatedAt, DateTime UpdatedAt, DateTime? LastSignInAt)
{
    /// <summary>The user with its groups: their names, and the roles they add to the user's own.</summary>
    public static async Task<Response> FromAsync(IdPUser user, IIdPDatabase db, CancellationToken cancellationToken)
    {
        var groups = await db.GroupsOfAsync(user, cancellationToken);
        return new Response(user.Id, user.UserName, user.Email, user.EmailConfirmed, user.FirstName, user.LastName, user.PhoneNumber, user.PhoneNumberConfirmed,
            user.Enabled, user.LockoutEnd, user.AccessFailedCount, user.TwoFactorEnabled, user.RecoveryCodes.Count, user.PasswordHash != null, user.Directory,
            user.Roles, user.EffectiveRoles(groups),
            groups.Select(g => new ResponseGroup(g.Id, g.Name)).ToList(), user.Claims, user.Attributes,
            user.Passkeys.Select(p => new ResponsePasskey(Base64Url.EncodeToString(p.CredentialId), p.Name, p.CreatedAt, p.IsBackedUp, p.IsUserVerified)).ToList(),
            user.Logins.Select(l => new ResponseLogin(l.LoginProvider, l.ProviderDisplayName, l.ProviderKey, l.LinkedAt)).ToList(),
            user.CreatedAt, user.UpdatedAt, user.LastSignInAt);
    }
}

public sealed record ResponseGroup(string Id, string Name);

public sealed record ResponsePasskey(string Id, string? Name, DateTimeOffset CreatedAt, bool Synced, bool UserVerified);

public sealed record ResponseLogin(string Provider, string? DisplayName, string ProviderKey, DateTime LinkedAt);
