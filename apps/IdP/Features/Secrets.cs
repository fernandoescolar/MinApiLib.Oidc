// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>Shared by the slices that add, remove and list secrets of clients and API resources.</summary>
public static class Secrets
{
    /// <summary>Identifies a secret without revealing its (hashed) value.</summary>
    public static string Fingerprint(Secret secret) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(secret.Value)))[..16];

    /// <summary>A new random secret, in clear for the caller and hashed for the store.</summary>
    public static (string Clear, Secret Stored) Generate(string? description, DateTime? expiration)
    {
        var clear = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (clear, Hashed(clear, description, expiration));
    }

    /// <summary>The secret to store for a value the caller chose.</summary>
    public static Secret Hashed(string clear, string? description, DateTime? expiration)
        => new(clear.Sha256(), description ?? $"Created {DateTime.UtcNow:yyyy-MM-dd}", expiration);
}
