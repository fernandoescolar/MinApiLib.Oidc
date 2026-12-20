// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.DPoP;

/// <summary>
/// What a <see cref="DPoPProofValidator"/> accepts.
/// </summary>
public sealed class DPoPProofValidationOptions
{
    /// <summary>
    /// ES256 and PS256 and, where the platform supports it, the post-quantum ML-DSA-44, ML-DSA-65 and ML-DSA-87.
    /// </summary>
    public static IReadOnlyCollection<string> DefaultAlgorithms { get; } =
    [
        SecurityAlgorithms.EcdsaSha256, SecurityAlgorithms.RsaSsaPssSha256,
        .. MLDsa.IsSupported ? new[] { SecurityAlgorithms.MlDsa44, SecurityAlgorithms.MlDsa65, SecurityAlgorithms.MlDsa87 } : []
    ];

    /// <summary>The algorithms accepted for proofs. Defaults to <see cref="DefaultAlgorithms"/>.</summary>
    public ICollection<string> SupportedAlgorithms { get; set; } = [.. DefaultAlgorithms];

    /// <summary>How long after <c>iat</c> a proof is accepted. Defaults to one minute.</summary>
    public TimeSpan ProofLifetime { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>The clock difference tolerated between the client and the server. Defaults to one minute.</summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(1);
}
