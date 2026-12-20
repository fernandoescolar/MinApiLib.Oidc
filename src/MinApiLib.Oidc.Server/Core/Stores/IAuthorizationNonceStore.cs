// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Stores;

public interface IAuthorizationNonceStore
{
    /// <summary>
    /// Stores the nonce token.
    /// </summary>
    /// <param name="nonce">The nonce.</param>
    /// <returns></returns>
    Task<string> StoreAuthorizationNonceAsync(AuthorizationNonce nonce);

    /// <summary>
    /// Gets the nonce token.
    /// </summary>
    /// <param name="nonce">The nonce.</param>
    /// <returns></returns>
    Task<AuthorizationNonce?> GetAuthorizationNonceAsync(string nonce);

    /// <summary>
    /// Removes the nonce token.
    /// </summary>
    /// <param name="nonce">The nonce.</param>
    /// <returns></returns>
    Task RemoveAuthorizationNonceAsync(string nonce);
}
