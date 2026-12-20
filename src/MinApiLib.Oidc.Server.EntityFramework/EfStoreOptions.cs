// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// Options of the Entity Framework Core stores.
/// </summary>
public sealed class EfStoreOptions
{
    /// <summary>
    /// Whether to store clients, identity resources, API resources, API scopes, trusted issuers and CORS origins in the
    /// database. Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseForConfiguration { get; set; } = true;

    /// <summary>
    /// Whether to store persisted grants (codes, refresh and reference tokens, consents, pushed requests, nonces) and
    /// device codes in the database. Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseForOperationalData { get; set; } = true;

    /// <summary>
    /// Whether to store the signing keys of automatic key management in the database. Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseForSigningKeys { get; set; } = true;

    /// <summary>
    /// How often expired grants and device codes are deleted; <see cref="TimeSpan.Zero"/> never deletes them. Defaults
    /// to 15 minutes. The server rejects expired entries until then.
    /// </summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromMinutes(15);
}
