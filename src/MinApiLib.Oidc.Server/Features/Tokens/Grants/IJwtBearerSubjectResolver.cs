// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Tokens.Grants;

/// <summary>
/// Finds the user that an assertion of a <see cref="TrustedIssuer"/> names.
/// </summary>
public interface IJwtBearerSubjectResolver
{
    /// <summary>
    /// The subject id of the user in this server, or <see langword="null"/> when there is none. The assertion is already
    /// validated; whether the user is active is checked afterwards with the <see cref="IProfileService"/>.
    /// </summary>
    /// <param name="issuer">The issuer of the assertion.</param>
    /// <param name="subject">The <c>sub</c> of the assertion.</param>
    /// <param name="claims">The claims of the assertion.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<string?> ResolveAsync(TrustedIssuer issuer, string subject, IReadOnlyCollection<Claim> claims, CancellationToken cancellationToken = default);
}
