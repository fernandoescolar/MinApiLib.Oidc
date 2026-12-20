// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetGroup;

public sealed record Response(ResponseGroup Group, IReadOnlyList<ResponseMember> Members);

public sealed record ResponseGroup(string Id, string Name, string? Description, IReadOnlyList<string> Roles, IReadOnlyDictionary<string, string> Attributes, long Members, DateTime CreatedAt);

public sealed record ResponseMember(string Id, string UserName, string? Email, bool EmailConfirmed, string DisplayName, bool Enabled, bool LockedOut, bool TwoFactorEnabled,
    IReadOnlyList<string> Roles, DateTime CreatedAt, DateTime? LastSignInAt)
{
    public static implicit operator ResponseMember(IdPUser u)
        => new(u.Id, u.UserName, u.Email, u.EmailConfirmed, u.DisplayName, u.Enabled, u.LockoutEnd > DateTimeOffset.UtcNow, u.TwoFactorEnabled, u.Roles, u.CreatedAt, u.LastSignInAt);
}
