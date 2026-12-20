// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>
/// Keeps what a message said while the user goes through the pages: encrypted in the address, so nobody can change it and
/// the message is checked only once.
/// </summary>
public sealed class SamlState(IDataProtectionProvider dataProtection)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    public string Protect<T>(T state) where T : class => ProtectorOf<T>().Protect(JsonSerializer.Serialize(state), Lifetime);

    /// <summary>What was kept, or null when it is not from here or it is too old.</summary>
    public T? Read<T>(string? value) where T : class
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(ProtectorOf<T>().Unprotect(value));
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return null;
        }
    }

    // Each kind has its own key, so one is never read as another.
    private ITimeLimitedDataProtector ProtectorOf<T>() => dataProtection.CreateProtector("IdP.Saml", typeof(T).Name).ToTimeLimitedDataProtector();
}
