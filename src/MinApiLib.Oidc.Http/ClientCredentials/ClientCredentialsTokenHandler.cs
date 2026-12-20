// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Http.ClientCredentials;

/// <summary>
/// Sends the access token of a client credentials client with each request.
/// </summary>
internal sealed class ClientCredentialsTokenHandler(
    string clientName,
    IClientCredentialsTokenManager tokens,
    DPoPNonceStore nonces,
    TimeProvider time,
    ILogger<ClientCredentialsTokenHandler> logger) : AccessTokenHandler(nonces, time, logger)
{
    protected override Task<AccessToken> GetAccessTokenAsync(bool forceRenewal, CancellationToken cancellationToken)
        => tokens.GetAccessTokenAsync(clientName, forceRenewal, cancellationToken);
}
