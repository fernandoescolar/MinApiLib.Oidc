// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// The token of the link that adds an external account to a user. It is a GET, so without it another site could send
/// the browser there, and the victim would end up with the account of the attacker as a way in.
/// </summary>
public sealed class ExternalLink(IDataProtectionProvider dataProtection)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
    private readonly ITimeLimitedDataProtector _protector = dataProtection.CreateProtector("IdP.ExternalLink").ToTimeLimitedDataProtector();

    public string CreateToken(string userId, string alias) => _protector.Protect(userId + "\n" + alias, Lifetime);

    public bool IsValid(string? token, string userId, string alias)
    {
        try
        {
            return !string.IsNullOrEmpty(token) && _protector.Unprotect(token) == userId + "\n" + alias;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
