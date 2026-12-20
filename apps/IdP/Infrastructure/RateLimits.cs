// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>
/// How many sign-ins, registrations and e-mails one address can ask for. The lockout stops many guesses on one account;
/// this slows one guess on many accounts, which is how leaked passwords are tried.
/// </summary>
public static class RateLimits
{
    public const string SignIn = "sign-in";

    /// <summary>The address of the caller, or the network that a provider gives to one of its customers with IPv6.</summary>
    public static RateLimitPartition<string> Partition(HttpContext http)
    {
        var limit = http.RequestServices.GetRequiredService<IOptions<IdPOptions>>().Value.SignIn.RequestsPerMinute;
        var address = http.Connection.RemoteIpAddress;
        if (limit <= 0 || address == null)
        {
            return RateLimitPartition.GetNoLimiter(string.Empty);
        }

        var key = address.IsIPv4MappedToIPv6 ? address.MapToIPv4().ToString()
            : address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8))
            : address.ToString();
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) });
    }
}
