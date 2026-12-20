// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// A signing key created by automatic key management, in its stored form.
/// </summary>
public class SerializedKey
{
    /// <summary>
    /// Gets or sets the format version.
    /// </summary>
    public int Version { get; set; } = 1;

    /// <summary>
    /// Gets or sets the key identifier, published as <c>kid</c>.
    /// </summary>
    public string Id { get; set; } = default!;

    /// <summary>
    /// Gets or sets the creation time (UTC).
    /// </summary>
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets when the key stops signing (UTC), if somebody rotated it before its time.
    /// </summary>
    public DateTime? Retired { get; set; }

    /// <summary>
    /// Gets or sets the signing algorithm.
    /// </summary>
    public string Algorithm { get; set; } = default!;

    /// <summary>
    /// Gets or sets the private key, base64 encoded: in PKCS#8, or the seed of an ML-DSA key, possibly protected with data protection.
    /// </summary>
    public string Data { get; set; } = default!;

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Data"/> is protected with data protection.
    /// </summary>
    public bool DataProtected { get; set; }
}
