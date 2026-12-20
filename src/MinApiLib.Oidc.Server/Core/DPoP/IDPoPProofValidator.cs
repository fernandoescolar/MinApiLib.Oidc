// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.DPoP;

/// <summary>
/// Validates DPoP proofs (RFC 9449).
/// </summary>
public interface IDPoPProofValidator
{
    /// <summary>
    /// Validates a DPoP proof.
    /// </summary>
    /// <param name="context">The proof and the request it must match.</param>
    Task<DPoPProofValidationResult> ValidateAsync(DPoPProofValidationContext context);
}
