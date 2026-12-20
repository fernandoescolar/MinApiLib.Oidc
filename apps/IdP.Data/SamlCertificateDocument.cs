// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>
/// A certificate of this server for SAML. The applications keep a copy of it, so it does not change by itself as the keys
/// of OpenID Connect do: an administrator creates the next one, gives it to the applications and then activates it.
/// </summary>
public sealed class SamlCertificateDocument
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>The certificate with its private key (PFX), protected with data protection.</summary>
    public string Pfx { get; set; } = default!;

    public string Thumbprint { get; set; } = default!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    /// <summary>When it started to sign. The last one activated signs; null for one that never did.</summary>
    public DateTime? ActivatedAt { get; set; }
}
