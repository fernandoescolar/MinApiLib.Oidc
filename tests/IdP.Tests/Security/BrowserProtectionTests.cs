// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>What the answers tell the browser, so that other sites cannot frame the pages, run scripts in them or read what they carry.</summary>
public sealed class BrowserProtectionTests(IdPFixture fixture)
{
    private static string? Header(HttpResponseMessage response, string name)
        => response.Headers.TryGetValues(name, out var values) || response.Content.Headers.TryGetValues(name, out values) ? string.Join(", ", values) : null;

    [Theory]
    [InlineData("/login?prompt=login")]
    [InlineData("/register")]
    [InlineData("/forgot-password")]
    [InlineData("/reset-password?userId=x&token=y")]
    [InlineData("/error")]
    [InlineData("/logout")]
    [InlineData("/account")]
    [InlineData("/admin")]
    [InlineData("/device")]
    public async Task A_page_cannot_be_framed_cached_or_run_the_scripts_of_others(string path)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var page = await admin.Get(path);

        Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);
        var policy = Header(page, "Content-Security-Policy") ?? string.Empty;
        Assert.Contains("default-src 'none'", policy, StringComparison.Ordinal);
        Assert.Contains("script-src 'self'", policy, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", policy, StringComparison.Ordinal);
        Assert.Contains("base-uri 'none'", policy, StringComparison.Ordinal);
        Assert.DoesNotContain("unsafe-eval", policy, StringComparison.Ordinal);
        Assert.Equal("DENY", Header(page, "X-Frame-Options"));
        Assert.Equal("nosniff", Header(page, "X-Content-Type-Options"));
        // The links of the e-mails carry their token in the address. Not no-referrer: the browser would hide the origin of our own forms.
        Assert.Equal("same-origin", Header(page, "Referrer-Policy"));
        Assert.Contains("no-store", Header(page, "Cache-Control"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/api/account/me")]
    [InlineData("/api/admin/users")]
    public async Task The_answers_of_the_apis_are_not_cached(string path)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get(path);

        Assert.Contains("no-store", Header(response, "Cache-Control") ?? string.Empty, StringComparison.Ordinal);
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
    }

    [Fact]
    public async Task The_pages_of_the_protocol_that_applications_frame_can_be_framed()
    {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("IdP:Storage:Provider", "InMemory")
            .ConfigureServices(services => services.Configure<MinApiLib.Oidc.Server.Core.Configuration.OidcServerOptions>(options => options.Endpoints.EnableCheckSessionEndpoint = true)));
        using var browser = factory.CreateClient();

        var response = await browser.Get("/connect/checksession");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(Header(response, "X-Frame-Options"));
        Assert.DoesNotContain("frame-ancestors", Header(response, "Content-Security-Policy"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_cookies_of_the_session_are_out_of_the_reach_of_scripts_and_of_http()
    {
        using var https = fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true, BaseAddress = new Uri("https://localhost") });
        var response = await Browser.SignInAsync(https, IdPFixture.AdminUserName, IdPFixture.AdminPassword);

        var cookies = response.Headers.GetValues("Set-Cookie").ToList();

        // The session id is for the check-session iframe of the specification, which reads it with a script.
        Assert.NotEmpty(cookies);
        Assert.All(cookies.Where(c => !c.StartsWith("idsrv.session=", StringComparison.Ordinal)), c => Assert.Contains("httponly", c, StringComparison.OrdinalIgnoreCase));
        Assert.All(cookies, c => Assert.Contains("secure", c, StringComparison.OrdinalIgnoreCase));
        Assert.All(cookies, c => Assert.Contains("samesite", c, StringComparison.OrdinalIgnoreCase));
    }
}
