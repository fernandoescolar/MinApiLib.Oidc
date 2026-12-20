// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateRole;

public sealed record Response(string Id, string Name, string? Description, bool BuiltIn, long Users)
{
    /// <summary>A role that was just created has no users yet.</summary>
    public static implicit operator Response(IdPRole role) => new(role.Id, role.Name, role.Description, role.BuiltIn, 0);
}
