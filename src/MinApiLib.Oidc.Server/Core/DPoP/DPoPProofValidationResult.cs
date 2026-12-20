// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.DPoP;

/// <summary>
/// The result of DPoP proof validation.
/// </summary>
public class DPoPProofValidationResult : ValidationResult
{
    /// <summary>
    /// Gets or sets the SHA-256 JWK thumbprint (RFC 7638) of the proof key, base64url encoded.
    /// </summary>
    public string? JsonWebKeyThumbprint { get; set; }

    /// <summary>
    /// Gets the confirmation claim (<c>cnf</c>) value that binds a token to the proof key.
    /// </summary>
    public string? Confirmation => JsonWebKeyThumbprint == null
        ? null
        : JsonSerializer.Serialize(new Dictionary<string, string> { { JwtClaimTypes.ConfirmationMethods.JwkThumbprint, JsonWebKeyThumbprint } });
}
