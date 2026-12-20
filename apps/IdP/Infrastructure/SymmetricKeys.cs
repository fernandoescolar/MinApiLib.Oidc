// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>
/// The symmetric keys of clients that authenticate with <c>client_secret_jwt</c>. The server needs the key itself, so it
/// is stored encrypted with Data Protection instead of hashed.
/// </summary>
public sealed class SymmetricKeys(IDataProtectionProvider dataProtection)
{
    // Marks encrypted values: the keys of clients seeded from the configuration are in clear.
    private const string Prefix = "dp:";

    /// <summary>The shortest key HS256 accepts, in UTF-8 bytes (RFC 7518 section 3.2).</summary>
    public const int MinimumLength = 32;

    private readonly IDataProtector _protector = dataProtection.CreateProtector("IdP.ClientSecretJwt");

    public string Protect(string key) => Prefix + _protector.Protect(key);

    /// <summary>The key in clear, or <c>null</c> when it was encrypted with a data protection key that is gone.</summary>
    public string? Read(string value)
    {
        if (!value.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return value;
        }

        try
        {
            return _protector.Unprotect(value[Prefix.Length..]);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
