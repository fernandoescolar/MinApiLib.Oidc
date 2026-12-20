// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

/// <summary>What the sign-in tests need: the console a browser lands on, and the cookie an external provider leaves.</summary>
internal static class SignInTestData
{
    private const string ExternalScheme = MinApiLib.Oidc.Server.OidcServerConstants.ExternalCookieAuthenticationScheme;

    /// <summary>The user of the session, as the account console shows it; null when the browser is not signed in.</summary>
    public static async Task<JsonElement?> SessionUserAsync(HttpClient browser)
    {
        var console = await browser.Get("/account");
        if (console.StatusCode != HttpStatusCode.OK)
        {
            return null;
        }

        var (appId, model) = await Pages.ReadAsync(console);
        Assert.Equal("account", appId);
        return model.GetProperty("user");
    }

    public static string[] Amr(JsonElement user) => user.GetProperty("amr").EnumerateArray().Select(a => a.GetString()!).ToArray();

    /// <summary>
    /// The cookie the external provider's handler would leave after a sign-in there: the claims it gave, and the items
    /// the challenge put in the properties.
    /// </summary>
    public static string ExternalCookie(IdPFixture fixture, string scheme, IEnumerable<KeyValuePair<string, string>> claims, string mode = "signin", string linkTo = "", string? returnUrl = "/account")
    {
        var options = fixture.Factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>>().Get(ExternalScheme);
        var identity = new System.Security.Claims.ClaimsIdentity(claims.Select(c => new System.Security.Claims.Claim(c.Key, c.Value)), scheme);
        var properties = new Microsoft.AspNetCore.Authentication.AuthenticationProperties
        {
            Items = { ["scheme"] = scheme, ["returnUrl"] = returnUrl, ["mode"] = mode, ["linkTo"] = linkTo }
        };
        var ticket = new Microsoft.AspNetCore.Authentication.AuthenticationTicket(new System.Security.Claims.ClaimsPrincipal(identity), properties, ExternalScheme);
        return options.Cookie.Name + "=" + options.TicketDataFormat.Protect(ticket);
    }

    /// <summary>Comes back from the external provider to the callback, with the cookie it left; keeps the cookies it gets.</summary>
    public static async Task<HttpResponseMessage> CallbackAsync(HttpClient browser, string externalCookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/external/callback", UriKind.Relative));
        request.Headers.Add("Cookie", externalCookie);
        return await browser.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>A browser that sends only the cookies a test gives it.</summary>
    public static HttpClient CookielessBrowser(IdPFixture fixture)
        => fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    /// <summary>Asks the authorize endpoint without a session; answers the return URL it gives to the login page.</summary>
    public static async Task<string> LoginReturnUrlAsync(HttpClient browser, string authorizeUrl)
    {
        var authorize = await browser.Get(authorizeUrl);
        Assert.Equal(HttpStatusCode.Redirect, authorize.StatusCode);
        var location = authorize.Headers.Location!;
        var absolute = location.IsAbsoluteUri ? location : new Uri(new Uri("http://localhost"), location);
        Assert.Equal("/login", absolute.AbsolutePath);
        return System.Web.HttpUtility.ParseQueryString(absolute.Query)["returnUrl"]!;
    }

    /// <summary>Posts the login form for the return URL.</summary>
    public static Task<HttpResponseMessage> PostLoginAsync(HttpClient browser, string userName, string password, string returnUrl)
        => AccountTestData.PostPageFormAsync(browser, "/login?returnUrl=" + Uri.EscapeDataString(returnUrl), "/login", new Dictionary<string, string>
        {
            ["username"] = userName,
            ["password"] = password,
            ["returnUrl"] = returnUrl
        });
}
