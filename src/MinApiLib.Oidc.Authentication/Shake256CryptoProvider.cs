// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Authentication;

/// <summary>Creates <see cref="Shake256HashAlgorithm"/>, and leaves the rest to the provider there was.</summary>
internal sealed class Shake256CryptoProvider(ICryptoProvider? inner) : ICryptoProvider
{
    public const string Algorithm = "SHAKE256";

    public bool IsSupportedAlgorithm(string algorithm, params object[] args)
        => algorithm == Algorithm || inner?.IsSupportedAlgorithm(algorithm, args) == true;

    public object Create(string algorithm, params object[] args)
        => algorithm == Algorithm ? new Shake256HashAlgorithm() : inner!.Create(algorithm, args);

    public void Release(object cryptoInstance)
    {
        if (cryptoInstance is Shake256HashAlgorithm hash)
        {
            hash.Dispose();
        }
        else
        {
            inner?.Release(cryptoInstance);
        }
    }
}
