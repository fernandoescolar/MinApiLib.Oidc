// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// Provides automatically managed signing keys (see <see cref="KeyManagementOptions"/>).
/// </summary>
public interface ISigningKeyManager
{
    /// <summary>
    /// Gets a value indicating whether automatic key management is enabled.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// The credential that currently signs for each configured algorithm.
    /// </summary>
    Task<IReadOnlyList<SigningCredentials>> GetSigningCredentialsAsync();

    /// <summary>
    /// Every key that must be published for validation: announced, active and retained keys.
    /// </summary>
    Task<IReadOnlyList<SecurityKeyInfo>> GetValidationKeysAsync();

    /// <summary>
    /// The keys and what each one is for, without the ones this instance cannot read.
    /// </summary>
    Task<IReadOnlyList<ManagedSigningKey>> GetManagedKeysAsync();

    /// <summary>
    /// Changes the key that signs for an algorithm without waiting for its time. The other key, the next one if there was one
    /// or a new one, signs after <see cref="KeyManagementOptions.KeyCacheDuration"/>, when every instance publishes it.
    /// The old one stays published for <see cref="KeyManagementOptions.RetentionDuration"/>, so its tokens are still valid.
    /// </summary>
    /// <param name="algorithm">One of <see cref="KeyManagementOptions.SigningAlgorithms"/>.</param>
    /// <exception cref="ArgumentException">The server does not sign with that algorithm.</exception>
    Task RotateAsync(string algorithm);

    /// <summary>
    /// Deletes a key that somebody else may have. The tokens it signed stop being valid, and another key signs at once. The
    /// other instances do it within <see cref="KeyManagementOptions.KeyCacheDuration"/>, and the applications and APIs
    /// when they read the key set again.
    /// </summary>
    /// <param name="id">The key identifier.</param>
    /// <returns>Whether there was such a key.</returns>
    Task<bool> RevokeAsync(string id);
}
