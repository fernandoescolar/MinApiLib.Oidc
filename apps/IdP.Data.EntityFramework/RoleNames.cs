// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal static class RoleNames
{
    /// <summary>The list with another name for the role, or without it when the new name is null.</summary>
    public static List<string> Rename(List<string> roles, string role, string? newName)
        => newName == null ? [.. roles.Where(r => r != role)] : [.. roles.Select(r => r == role ? newName : r)];
}
