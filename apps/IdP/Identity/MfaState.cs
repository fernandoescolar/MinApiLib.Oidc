// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// The user whose password or external account was accepted and who must now give a second factor: in an encrypted
/// cookie for the <c>/login/mfa</c> page, valid for five minutes while nothing changes in the account.
/// </summary>
public sealed class MfaState(IDataProtectionProvider dataProtection)
{
    private const string CookieName = "idp.mfa";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    private readonly ITimeLimitedDataProtector _protector = dataProtection.CreateProtector("IdP.Login.Mfa").ToTimeLimitedDataProtector();

    /// <param name="UserId">The user.</param>
    /// <param name="SecurityStamp">The one of the user when the first step was accepted.</param>
    /// <param name="Provider">The external provider of the first step, or null when it was the password.</param>
    /// <param name="ReturnUrl">Where to go after the second step.</param>
    public sealed record Pending(string UserId, string SecurityStamp, string? Provider, string? ReturnUrl);

    /// <summary>The user that is in the second step, if it can still go on: a new password or a disabled account ends it.</summary>
    public async Task<(Pending Pending, IdPUser User)?> FindAsync(HttpContext http, UserManager<IdPUser> users)
    {
        var pending = Peek(http);
        var user = pending == null ? null : await users.FindByIdAsync(pending.UserId);
        return user is { Enabled: true, TwoFactorEnabled: true } && user.SecurityStamp == pending!.SecurityStamp ? (pending, user) : null;
    }

    public void Save(HttpContext http, IdPUser user, string? provider, string? returnUrl)
        => Save(http, new Pending(user.Id, user.SecurityStamp ?? string.Empty, provider, returnUrl));

    private void Save(HttpContext http, Pending pending)
        => http.Response.Cookies.Append(CookieName, _protector.Protect(JsonSerializer.Serialize(pending), Lifetime), new CookieOptions
        {
            HttpOnly = true,
            Secure = http.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = PageRoutes.Login,
            MaxAge = Lifetime,
            IsEssential = true
        });

    public Pending? Peek(HttpContext http)
    {
        if (!http.Request.Cookies.TryGetValue(CookieName, out var value))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Pending>(_protector.Unprotect(value));
        }
        catch (CryptographicException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Clear(HttpContext http) => http.Response.Cookies.Delete(CookieName, new CookieOptions { Path = PageRoutes.Login, Secure = http.Request.IsHttps });
}
