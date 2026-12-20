// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.DPoP;

/// <summary>
/// Remembers the proofs a server has accepted, so each is accepted once (RFC 9449 section 11.1).
/// </summary>
public interface IDPoPReplayCache
{
    /// <summary>Records a proof until it expires.</summary>
    /// <param name="key">The proof: its key thumbprint and <c>jti</c>.</param>
    /// <param name="expiresAt">When the proof can no longer be accepted anyway, and can be forgotten.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="false"/> when the proof was already recorded: a replay.</returns>
    ValueTask<bool> TryAddAsync(string key, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
}
