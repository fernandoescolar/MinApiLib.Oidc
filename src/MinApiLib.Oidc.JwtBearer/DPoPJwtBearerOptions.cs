// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.JwtBearer;

/// <summary>
/// DPoP settings of a JWT bearer scheme.
/// </summary>
public sealed class DPoPJwtBearerOptions
{
    /// <summary>Which access tokens the scheme accepts. Defaults to <see cref="DPoPTokenMode.Allowed"/>.</summary>
    public DPoPTokenMode Mode { get; set; } = DPoPTokenMode.Allowed;

    /// <summary>The algorithms accepted for proofs, announced in the challenge. Defaults to <see cref="DPoPProofValidationOptions.DefaultAlgorithms"/>.</summary>
    public ICollection<string> SupportedAlgorithms { get; set; } = [.. DPoPProofValidationOptions.DefaultAlgorithms];

    /// <summary>How long after <c>iat</c> a proof is accepted. Defaults to one minute.</summary>
    public TimeSpan ProofLifetime { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>The clock difference tolerated between clients and the API. Defaults to one minute.</summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or sets whether proofs must carry a nonce the API issued (RFC 9449 section 9), which limits how far ahead
    /// a stolen key can make proofs. A proof without a valid one gets <c>401</c> with <c>use_dpop_nonce</c> and a new
    /// nonce in <c>DPoP-Nonce</c>, and the client sends the request again with it. Defaults to <see langword="false"/>.
    /// </summary>
    public bool RequireNonce { get; set; }

    /// <summary>How long a nonce is accepted. Defaults to five minutes.</summary>
    public TimeSpan NonceLifetime { get; set; } = TimeSpan.FromMinutes(5);

    internal DPoPProofValidationOptions ToValidationOptions() => new()
    {
        SupportedAlgorithms = SupportedAlgorithms,
        ProofLifetime = ProofLifetime,
        ClockSkew = ClockSkew
    };
}
