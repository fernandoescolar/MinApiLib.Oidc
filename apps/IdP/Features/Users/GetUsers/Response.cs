// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetUsers;

public sealed record ResponseItem(string Id, string UserName, string? Email, bool EmailConfirmed, string DisplayName, bool Enabled, bool LockedOut, bool TwoFactorEnabled,
    IReadOnlyList<string> Roles, DateTime CreatedAt, DateTime? LastSignInAt, string? Directory)
{
    public static implicit operator ResponseItem(IdPUser u)
        => new(u.Id, u.UserName, u.Email, u.EmailConfirmed, u.DisplayName, u.Enabled, u.LockoutEnd > DateTimeOffset.UtcNow, u.TwoFactorEnabled, u.Roles, u.CreatedAt, u.LastSignInAt, u.Directory);
}
