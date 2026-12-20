// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Tokens.Grants;

/// <summary>
/// Takes <c>sub</c> as a subject id of this server. The other <see cref="TrustedIssuerSubjectType"/> values need a user
/// store: <c>MinApiLib.Oidc.Identity</c> has a resolver for them.
/// </summary>
[RegisterInIServiceCollection(typeof(IJwtBearerSubjectResolver))]
public class DefaultJwtBearerSubjectResolver : IJwtBearerSubjectResolver
{
    /// <inheritdoc />
    public Task<string?> ResolveAsync(TrustedIssuer issuer, string subject, IReadOnlyCollection<Claim> claims, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issuer);

        return issuer.SubjectType == TrustedIssuerSubjectType.SubjectId
            ? Task.FromResult<string?>(subject)
            : throw new NotSupportedException($"Register an IJwtBearerSubjectResolver to find users by {issuer.SubjectType}.");
    }
}
