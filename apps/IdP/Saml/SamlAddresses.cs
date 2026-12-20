// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>What this server is for the applications of SAML.</summary>
public sealed class SamlAddresses(IIssuerNameService issuer)
{
    /// <summary>The entity identifier, which is also where the metadata is.</summary>
    public Task<string> GetEntityIdAsync() => GetAsync(PageRoutes.SamlMetadata);

    /// <summary>The public address of a path of this server.</summary>
    public async Task<string> GetAsync(string path) => (await issuer.GetCurrentAsync()).TrimEnd('/') + path;

    /// <summary>Checks that a message was for this address, when it says one: a message for another server is not valid here.</summary>
    /// <exception cref="SamlException">It was for another.</exception>
    public async Task CheckAsync(string? destination, string path)
    {
        if (destination != null && !string.Equals(destination.TrimEnd('/'), await GetAsync(path), StringComparison.Ordinal))
        {
            throw new SamlException("The message is for another server.");
        }
    }
}
