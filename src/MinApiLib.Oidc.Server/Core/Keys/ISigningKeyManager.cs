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
}
