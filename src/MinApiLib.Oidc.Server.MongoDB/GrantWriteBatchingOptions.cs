// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.MongoDB;

/// <summary>
/// Options for writing persisted grants to MongoDB in batches.
/// </summary>
/// <remarks>
/// <para>
/// A batched grant is kept in memory until its batch is written. The instance that stored it reads it from memory
/// meanwhile, but other instances don't see it until the batch is written, at most <see cref="MaxDelay"/> later.
/// Removing grants is never batched.
/// </para>
/// <para>
/// That is why only refresh tokens and consents are batched by default: they are read again minutes later, not
/// milliseconds. An authorization code or a reference token is usually read by another instance at once (the token
/// endpoint, introspection), so batching them only makes sense with sticky sessions.
/// </para>
/// <para>
/// A batch that fails is logged and dropped; the request that stored the grant has already succeeded.
/// </para>
/// </remarks>
public sealed class GrantWriteBatchingOptions
{
    /// <summary>
    /// Whether to write persisted grants in batches. Defaults to <see langword="false"/>.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// How long a grant waits at most before its batch is written. Defaults to one second.
    /// </summary>
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How many grants a batch holds at most; a full batch is written at once. Defaults to 100.
    /// </summary>
    public int MaxBatchSize { get; set; } = 100;

    /// <summary>
    /// The grant types to batch. The others are written at once. Defaults to <c>refresh_token</c> and
    /// <c>user_consent</c>.
    /// </summary>
    public ISet<string> GrantTypes { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        OidcServerConstants.PersistedGrantTypes.RefreshToken,
        OidcServerConstants.PersistedGrantTypes.UserConsent,
    };
}
