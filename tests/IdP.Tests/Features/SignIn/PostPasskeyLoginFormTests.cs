// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class PostPasskeyLoginFormTests(IdPFixture fixture)
{
    private static async Task<string> RequestOptionsAsync(HttpClient browser)
    {
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/login");
        var response = await browser.PostForm("/login/passkey/options", new Dictionary<string, string> { [antiforgery.Key] = antiforgery.Value });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Text();
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient browser, string credential, string? returnUrl = null)
        => AccountTestData.PostPageFormAsync(browser, "/login", "/login/passkey", new Dictionary<string, string> { ["credential"] = credential, ["returnUrl"] = returnUrl ?? string.Empty });

    private async Task<(FakeAuthenticator Authenticator, string UserId, string UserName)> UserWithPasskeyAsync(HttpClient admin)
    {
        var (signedIn, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var authenticator = new FakeAuthenticator();
        Assert.Equal(HttpStatusCode.OK, (await AccountTestData.RegisterPasskeyAsync(browser, authenticator)).StatusCode);
        return (authenticator, id, userName);
    }

    [Fact]
    public async Task Signs_in_with_the_passkey()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (authenticator, _, userName) = await UserWithPasskeyAsync(admin);
        using var _ = authenticator;
        using var browser = fixture.CreateBrowser();
        var options = await RequestOptionsAsync(browser);

        var response = await PostAsync(browser, authenticator.Sign(options), "/account/security");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account/security", response.Headers.Location?.ToString());
        var user = (await SignInTestData.SessionUserAsync(browser))!.Value;
        Assert.Equal(userName, user.GetProperty("userName").GetString());
        Assert.Equal(["hwk", "mfa"], SignInTestData.Amr(user));
    }

    [Fact]
    public async Task Shows_an_error_when_no_options_were_asked_for()
    {
        using var browser = fixture.CreateBrowser();

        var response = await PostAsync(browser, "{}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("The passkey sign-in expired. Try again.", (await Pages.ReadAsync(response)).Model.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Shows_an_error_when_the_passkey_is_not_accepted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        using var unknown = new FakeAuthenticator();
        using var browser = fixture.CreateBrowser();
        // A passkey the server never registered.
        unknown.Create($$"""{"user":{"id":"{{System.Buffers.Text.Base64Url.EncodeToString(Guid.NewGuid().ToByteArray())}}"},"challenge":"AAAA"}""");
        var options = await RequestOptionsAsync(browser);

        var response = await PostAsync(browser, unknown.Sign(options));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("The passkey was not accepted:", (await Pages.ReadAsync(response)).Model.GetProperty("error").GetString(), StringComparison.Ordinal);
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Shows_an_error_for_a_disabled_account()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (authenticator, id, _) = await UserWithPasskeyAsync(admin);
        using var _ = authenticator;
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{id}", new { enabled = false })).StatusCode);
        using var browser = fixture.CreateBrowser();
        var options = await RequestOptionsAsync(browser);

        var response = await PostAsync(browser, authenticator.Sign(options));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("This account cannot sign in right now.", (await Pages.ReadAsync(response)).Model.GetProperty("error").GetString());
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
    }
}
