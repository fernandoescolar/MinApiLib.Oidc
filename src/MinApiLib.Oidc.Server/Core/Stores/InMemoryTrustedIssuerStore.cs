// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Stores;

/// <summary>
/// In-memory trusted issuers. Without any registered, no issuer is trusted.
/// </summary>
[RegisterInIServiceCollection(typeof(ITrustedIssuerStore))]
public class InMemoryTrustedIssuerStore : ITrustedIssuerStore
{
    private readonly IEnumerable<TrustedIssuer> _issuers;

    /// <summary>
    /// Initializes a new instance of the <see cref="InMemoryTrustedIssuerStore"/> class.
    /// </summary>
    /// <param name="issuers">The issuers.</param>
    public InMemoryTrustedIssuerStore(IEnumerable<TrustedIssuer> issuers)
    {
        if (issuers.HasDuplicates(i => i.Issuer))
        {
            throw new ArgumentException("Trusted issuers must not contain duplicate issuers");
        }

        _issuers = issuers;
    }

    /// <inheritdoc />
    public Task<TrustedIssuer?> FindByIssuerAsync(string issuer, CancellationToken cancellationToken = default)
        => Task.FromResult(_issuers.SingleOrDefault(i => string.Equals(i.Issuer, issuer, StringComparison.Ordinal)));
}
