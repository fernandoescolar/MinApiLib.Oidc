// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.DPoP;

/// <summary>
/// What a <see cref="DPoPProofValidator"/> accepts.
/// </summary>
public sealed class DPoPProofValidationOptions
{
    /// <summary>The algorithms accepted for proofs. Defaults to ES256 and PS256.</summary>
    public ICollection<string> SupportedAlgorithms { get; set; } = [SecurityAlgorithms.EcdsaSha256, SecurityAlgorithms.RsaSsaPssSha256];

    /// <summary>How long after <c>iat</c> a proof is accepted. Defaults to one minute.</summary>
    public TimeSpan ProofLifetime { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>The clock difference tolerated between the client and the server. Defaults to one minute.</summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(1);
}
