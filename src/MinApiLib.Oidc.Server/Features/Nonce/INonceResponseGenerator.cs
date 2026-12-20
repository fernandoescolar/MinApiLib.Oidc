// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Nonce;

/// <summary>
/// Interface for the nonce response generator
/// </summary>
public interface INonceResponseGenerator
{
    /// <summary>
    /// Creates the response.
    /// </summary>
    /// <param name="validationResult">The nonce request validation result.</param>
    /// <returns></returns>
    Task<NonceResponse> ProcessAsync(NonceRequestValidationResult validationResult);
}
