// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityModel 7.0.0 (https://github.com/IdentityModel/IdentityModel): test-only protocol client.

#nullable enable



namespace MinApiLib.Oidc.Server.IntegrationTests.ProtocolClient.Jwk;

/// <summary>
/// Extensions for JsonWebKey
/// </summary>
public static class JsonWebKeyExtensions
{
    /// <summary>
    /// Converts a JSON web key to a URL safe string.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns></returns>
    public static string ToJwkString(this JsonWebKey key)
    {
        var json = JsonSerializer.Serialize(key, JwkSourceGenerationContext.Default.JsonWebKey);
        return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(json));
    }
}