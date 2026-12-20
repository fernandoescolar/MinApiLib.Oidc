// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>An application that reads the LDAP server.</summary>
public sealed class LdapAccountDocument
{
    /// <summary>Its name, in lower case: the <c>cn</c> it binds with.</summary>
    public string Name { get; set; } = default!;

    /// <summary>The SHA-256 of its password, in lower-case hex. The password is random, so it needs no salt.</summary>
    public string Hash { get; set; } = default!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The administrator that created it.</summary>
    public string? CreatedBy { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? LastUsedAt { get; set; }

    public bool IsExpired => ExpiresAt != null && ExpiresAt <= DateTime.UtcNow;
}
