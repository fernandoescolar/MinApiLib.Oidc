// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>
/// A bearer token of the SCIM API, for a provisioning system (Entra ID, Okta, ...). Only its SHA-256 hash is kept;
/// the value is shown once, when it is created.
/// </summary>
public sealed class ScimTokenDocument
{
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = default!;

    /// <summary>The SHA-256 of the token, in lower-case hex.</summary>
    public string Hash { get; set; } = default!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The administrator that created it.</summary>
    public string? CreatedBy { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? LastUsedAt { get; set; }
}
