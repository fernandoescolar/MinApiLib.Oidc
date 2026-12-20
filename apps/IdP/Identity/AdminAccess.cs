// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// Whether somebody is an administrator now. The role in a session or an access token says that it was one when it
/// signed in, so it is not enough: the database has the last word, on every request.
/// </summary>
public sealed class AdminAccess(IIdPDatabase db)
{
    /// <summary>The session or token was given with the role, and its user still has it, directly or through a group, and is enabled.</summary>
    public async Task<bool> IsAdminAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (!principal.HasClaim(JwtClaimTypes.Role, ApiAuth.AdminRole) || principal.FindFirst(JwtClaimTypes.Subject)?.Value is not { Length: > 0 } id)
        {
            return false;
        }

        return await db.Users.FindAsync(u => u.Id == id, cancellationToken) is { Enabled: true } user && await IsAdminAsync(user, cancellationToken);
    }

    /// <summary>Whether the user has the role, directly or through a group.</summary>
    public async Task<bool> IsAdminAsync(IdPUser user, CancellationToken cancellationToken)
        => user.EffectiveRoles(await db.GroupsOfAsync(user, cancellationToken)).Contains(ApiAuth.AdminRole, StringComparer.OrdinalIgnoreCase);
}
