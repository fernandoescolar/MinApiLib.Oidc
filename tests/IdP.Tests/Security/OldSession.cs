// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>A browser whose user signed in some time ago: the cookie the server would have given then.</summary>
internal static class OldSession
{
    public static async Task<string> UserAsync(HttpClient browser) => (await browser.GetJson("/api/account/me")).GetProperty("id").GetString()!;

    public static HttpClient From(IdPFixture fixture, string userId, TimeSpan age)
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdPUser>>();
        var user = users.FindByIdAsync(userId).GetAwaiter().GetResult()!;
        var signedIn = DateTimeOffset.UtcNow - age;
        var identity = new System.Security.Claims.ClaimsIdentity(
        [
            new("sub", user.Id), new("name", user.UserName), new("preferred_username", user.UserName), new("idp", "local"), new("amr", "pwd"),
            new("auth_time", signedIn.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), System.Security.Claims.ClaimValueTypes.Integer64),
            new(OidcIdentityConstants.SecurityStampClaimType, user.SecurityStamp!),
            .. users.GetRolesAsync(user).GetAwaiter().GetResult().Select(r => new System.Security.Claims.Claim("role", r))
        ], "OidcServer", "name", "role");
        var scheme = MinApiLib.Oidc.Server.OidcServerConstants.DefaultCookieAuthenticationScheme;
        var options = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>>().Get(scheme);
        var properties = new Microsoft.AspNetCore.Authentication.AuthenticationProperties { IssuedUtc = signedIn, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1) };
        var cookie = options.TicketDataFormat.Protect(new(new System.Security.Claims.ClaimsPrincipal(identity), properties, scheme));
        var browser = fixture.Factory.CreateDefaultClient(new CookieHandler(options.Cookie.Name!, cookie));
        return browser;
    }

    /// <summary>The cookies of the browser, starting with the one of the session.</summary>
    private sealed class CookieHandler(string name, string value) : DelegatingHandler
    {
        private readonly Dictionary<string, string> _cookies = new(StringComparer.Ordinal) { [name] = value };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Headers.Add("Cookie", string.Join("; ", _cookies.Select(c => c.Key + "=" + c.Value)));
            var response = await base.SendAsync(request, cancellationToken);
            if (response.Headers.TryGetValues("Set-Cookie", out var set))
            {
                foreach (var cookie in set)
                {
                    var pair = cookie.Split(';')[0].Split('=', 2);
                    _cookies[pair[0]] = pair[1];
                }
            }

            return response;
        }
    }
}
