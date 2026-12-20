// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Validates the identity tokens signed with ML-DSA, the post-quantum signatures.
/// </summary>
public static class OpenIdConnectTokenHashExtensions
{
    /// <summary>
    /// Teaches the OpenID Connect handler the hash of <c>at_hash</c> and <c>c_hash</c> in the identity tokens signed with
    /// ML-DSA: without it, the handler refuses them. <c>AddOpenIdConnectTokens</c> calls it.
    /// </summary>
    /// <remarks>
    /// The hash is SHAKE256, as in the OpenID Connect Token Hash Algorithm Implementer's Guide 1.0. Where the platform does
    /// not have it, there is no ML-DSA either, and this does nothing.
    /// </remarks>
    public static OpenIdConnectOptions AddMLDsaTokenHashes(this OpenIdConnectOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var validator = options.ProtocolValidator;
        if (!Shake256.IsSupported || validator.CryptoProviderFactory.CustomCryptoProvider is Shake256CryptoProvider)
        {
            return options;
        }

        foreach (var algorithm in (string[])[SecurityAlgorithms.MlDsa44, SecurityAlgorithms.MlDsa65, SecurityAlgorithms.MlDsa87])
        {
            validator.HashAlgorithmMap.TryAdd(algorithm, Shake256CryptoProvider.Algorithm);
        }

        // A copy: the factory can be the default one, which the whole application shares.
        validator.CryptoProviderFactory = new CryptoProviderFactory(validator.CryptoProviderFactory)
        {
            CustomCryptoProvider = new Shake256CryptoProvider(validator.CryptoProviderFactory.CustomCryptoProvider)
        };
        return options;
    }
}
