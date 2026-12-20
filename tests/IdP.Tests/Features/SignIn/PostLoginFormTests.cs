// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class PostLoginFormTests(IdPFixture fixture)
{
    private static async Task<string?> ErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("login", appId);
        return model.GetProperty("error").GetString();
    }

    [Fact]
    public async Task Signs_in_with_the_password_and_goes_on_with_the_authorize_request()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        var userName = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, userName);
        using var browser = fixture.CreateBrowser();
        var returnUrl = await SignInTestData.LoginReturnUrlAsync(browser, FlowTestData.AuthorizeUrl(clientId));

        var response = await SignInTestData.PostLoginAsync(browser, userName, TestData.Password, returnUrl);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(returnUrl, response.Headers.Location?.ToString());
        Assert.Equal(["pwd"], SignInTestData.Amr((await SignInTestData.SessionUserAsync(browser))!.Value));
    }

    [Fact]
    public async Task Signs_in_with_the_email_too()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, userName);
        using var browser = fixture.CreateBrowser();

        var response = await Browser.SignInAsync(browser, userName + "@example.com", TestData.Password);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("nobody-at-all", TestData.Password)]
    [InlineData("", TestData.Password)]
    [InlineData(IdPFixture.AdminUserName, "")]
    public async Task Shows_an_error_for_unknown_credentials(string userName, string password)
    {
        using var browser = fixture.CreateBrowser();

        var response = await Browser.SignInAsync(browser, userName, password);

        Assert.StartsWith("Invalid user name or password.", await ErrorAsync(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Shows_an_error_for_a_disabled_account()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{id}", new { enabled = false })).StatusCode);
        using var browser = fixture.CreateBrowser();

        var response = await Browser.SignInAsync(browser, userName, TestData.Password);

        Assert.Equal("This account is disabled.", await ErrorAsync(response));
    }

    [Fact]
    public async Task Locks_the_account_after_too_many_failures()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, userName);
        using var browser = fixture.CreateBrowser();
        for (var i = 0; i < 5; i++)
        {
            await Browser.SignInAsync(browser, userName, "Wrong-123456");
        }

        var response = await Browser.SignInAsync(browser, userName, TestData.Password);

        // The right password does not sign in, and the answer is the one of a wrong password.
        Assert.StartsWith("Invalid user name or password.", await ErrorAsync(response), StringComparison.Ordinal);
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Asks_to_verify_the_email_first_when_the_server_requires_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, userName);
        await using var factory = Registration.RegistrationTestData.WithSettings(fixture, ("IdP:Registration:RequireEmailVerification", "true"));
        using var browser = Registration.RegistrationTestData.Browser(factory);

        var response = await Browser.SignInAsync(browser, userName, TestData.Password);

        Assert.StartsWith("Verify your e-mail address first", await ErrorAsync(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Asks_for_the_second_factor_of_a_user_with_an_authenticator()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, _, _, _, _) = await AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;

        Assert.Null(await SignInTestData.SessionUserAsync(browser));
        Assert.Equal(HttpStatusCode.OK, (await browser.Get("/login/mfa")).StatusCode);
    }

    [Fact]
    public async Task Refuses_a_password_when_the_client_needs_a_passkey()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        using var browser = fixture.CreateBrowser();
        var returnUrl = await SignInTestData.LoginReturnUrlAsync(browser, FlowTestData.AuthorizeUrl(clientId) + "&acr_values=phr");

        var response = await SignInTestData.PostLoginAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword, returnUrl);

        Assert.Equal("This application needs a passkey.", await ErrorAsync(response));
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Refuses_a_password_alone_when_the_client_needs_a_second_factor()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        using var browser = fixture.CreateBrowser();
        var returnUrl = await SignInTestData.LoginReturnUrlAsync(browser, FlowTestData.AuthorizeUrl(clientId) + "&acr_values=mfa");

        var response = await SignInTestData.PostLoginAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword, returnUrl);

        Assert.StartsWith("This application needs a second factor.", await ErrorAsync(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Refuses_a_local_sign_in_when_the_client_does_not_accept_one()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("external-only");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            allowedGrantTypes = new[] { "authorization_code" },
            redirectUris = new[] { FlowTestData.RedirectUri },
            allowedScopes = new[] { "openid" },
            enableLocalLogin = false
        })).StatusCode);
        using var browser = fixture.CreateBrowser();
        var returnUrl = await SignInTestData.LoginReturnUrlAsync(browser, FlowTestData.AuthorizeUrl(clientId, "openid"));

        var response = await SignInTestData.PostLoginAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword, returnUrl);

        Assert.Equal("This application does not accept a local sign-in.", await ErrorAsync(response));
    }

    [Fact]
    public async Task Returns_400_without_the_antiforgery_token()
    {
        using var browser = fixture.CreateBrowser();
        await browser.Get("/login");

        var response = await browser.PostForm("/login", new Dictionary<string, string> { ["username"] = IdPFixture.AdminUserName, ["password"] = IdPFixture.AdminPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
    }
}
