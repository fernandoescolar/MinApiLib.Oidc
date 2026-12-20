// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateGroup;

public sealed record Response(string Id, string Name, string? Description, IReadOnlyList<string> Roles, IReadOnlyDictionary<string, string> Attributes, long Members, DateTime CreatedAt)
{
    /// <summary>A group that was just created has no members yet.</summary>
    public static implicit operator Response(IdPGroup group)
        => new(group.Id, group.Name, group.Description, group.Roles, group.Attributes, 0, group.CreatedAt);
}
