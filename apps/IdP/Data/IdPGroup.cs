// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>A group of users: its roles are added to those of its members, and its name is issued as the <c>groups</c> claim.</summary>
public sealed class IdPGroup
{
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = default!;

    public string? Description { get; set; }

    /// <summary>The identifier of the group in the system that provisions it (SCIM <c>externalId</c>).</summary>
    public string? ExternalId { get; set; }

    public List<string> Roles { get; set; } = [];

    public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.Ordinal);

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>When the group last changed; <c>null</c> for groups from before this was recorded.</summary>
    public DateTime? UpdatedAt { get; set; }
}
