// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>Shared by the slices that assign roles and groups: creating and updating users and groups.</summary>
public static class RolesAndGroups
{
    /// <summary>Checks that every role exists and every group exists; returns the error, if any.</summary>
    public static async Task<string?> CheckAsync(IIdPDatabase db, List<string>? roles, List<string>? groups, CancellationToken cancellationToken)
    {
        if (roles is { Count: > 0 })
        {
            var known = await db.Roles.ListAsync(r => r.Select(role => role.Name), cancellationToken);
            var unknown = roles.Except(known, StringComparer.OrdinalIgnoreCase).ToList();
            if (unknown.Count > 0)
            {
                return $"Unknown roles: {string.Join(", ", unknown)}.";
            }
        }

        if (groups is { Count: > 0 })
        {
            var known = await db.Groups.ListAsync(g => g.Where(group => groups.Contains(group.Id)).Select(group => group.Id), cancellationToken);
            var unknown = groups.Except(known, StringComparer.Ordinal).ToList();
            if (unknown.Count > 0)
            {
                return $"Unknown groups: {string.Join(", ", unknown)}.";
            }
        }

        return null;
    }
}
