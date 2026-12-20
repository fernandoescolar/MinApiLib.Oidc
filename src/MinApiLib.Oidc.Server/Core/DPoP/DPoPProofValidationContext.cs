// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.DPoP;

/// <summary>
/// The input of DPoP proof validation.
/// </summary>
public class DPoPProofValidationContext
{
    /// <summary>
    /// Gets or sets the proof JWT from the <c>DPoP</c> header.
    /// </summary>
    public string ProofToken { get; set; } = default!;

    /// <summary>
    /// Gets or sets the HTTP method of the request (<c>htm</c>).
    /// </summary>
    public string Method { get; set; } = default!;

    /// <summary>
    /// Gets or sets the URL of the request without query and fragment (<c>htu</c>).
    /// </summary>
    public string Url { get; set; } = default!;

    /// <summary>
    /// Gets or sets the access token sent with the request. When set, the proof must carry its hash (<c>ath</c>).
    /// </summary>
    public string? AccessToken { get; set; }
}
