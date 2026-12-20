// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Stores;

/// <summary>
/// Retrieval of the issuers whose JWTs are accepted as authorization grants.
/// </summary>
public interface ITrustedIssuerStore
{
    /// <summary>
    /// Finds an issuer by its identifier, enabled or not.
    /// </summary>
    /// <param name="issuer">The <c>iss</c> of an assertion that has not been validated yet.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The issuer, or <see langword="null"/> when it is not trusted.</returns>
    Task<TrustedIssuer?> FindByIssuerAsync(string issuer, CancellationToken cancellationToken = default);
}
