// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.DPoP;

/// <summary>
/// The outcome of <see cref="DPoPProofValidator.ValidateAsync"/>.
/// </summary>
public sealed record DPoPProofValidationResult
{
    /// <summary>Why the proof was rejected, or <see langword="null"/> when it is valid.</summary>
    public string? Error { get; init; }

    /// <summary>Gets whether the proof is valid.</summary>
    public bool IsValid => Error == null;

    /// <summary>The RFC 7638 thumbprint of the proof's key, to compare with <c>cnf.jkt</c> of the access token.</summary>
    public string? Thumbprint { get; init; }

    /// <summary>The <c>nonce</c> of the proof, for servers that issue nonces.</summary>
    public string? Nonce { get; init; }

    /// <summary>The exception behind <see cref="Error"/>, when reading the proof or checking its signature threw, for logging.</summary>
    public Exception? Exception { get; init; }

    internal static DPoPProofValidationResult Failed(string error, Exception? exception = null) => new() { Error = error, Exception = exception };
}
