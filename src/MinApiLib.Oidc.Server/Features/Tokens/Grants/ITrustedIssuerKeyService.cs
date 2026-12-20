// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Tokens.Grants;

/// <summary>
/// Gets the signing keys of a <see cref="TrustedIssuer"/>.
/// </summary>
public interface ITrustedIssuerKeyService
{
    /// <summary>
    /// The current keys of the issuer.
    /// </summary>
    /// <param name="issuer">The issuer.</param>
    /// <param name="refresh">Whether to read published keys again, because an assertion was signed with an unknown one.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<IReadOnlyCollection<SecurityKey>> GetKeysAsync(TrustedIssuer issuer, bool refresh = false, CancellationToken cancellationToken = default);
}
