// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Registration;

public sealed class PostRegisterFormTests(IdPFixture fixture)
{
    private static async Task<JsonElement> ErrorPageAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("register", appId);
        return model;
    }

    [Fact]
    public async Task Creates_the_user_signs_them_in_and_returns()
    {
        using var browser = fixture.CreateBrowser();
        var userName = TestData.NewName("carol");

        var response = await RegistrationTestData.RegisterAsync(browser, $" {userName} ", userName + "@example.com", "Carol-123456", "/account/security");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account/security", response.Headers.Location?.ToString());
        var me = await browser.GetJson("/api/account/me");
        Assert.Equal(userName, me.GetProperty("userName").GetString());
        Assert.Equal("Carol", me.GetProperty("firstName").GetString());
        Assert.False(me.GetProperty("emailConfirmed").GetBoolean());
    }

    [Theory]
    [InlineData(null, "x@example.com", "Carol-123456")]
    [InlineData("carol", "  ", "Carol-123456")]
    [InlineData("carol", "x@example.com", null)]
    public async Task Asks_again_when_a_required_field_is_missing(string? userName, string? email, string? password)
    {
        using var browser = fixture.CreateBrowser();

        var model = await ErrorPageAsync(await RegistrationTestData.RegisterAsync(browser, userName, email, password));

        Assert.Equal("User name, e-mail and password are required.", model.GetProperty("error").GetString());
        Assert.Equal("Carol", model.GetProperty("values").GetProperty("firstName").GetString());
    }

    [Fact]
    public async Task Asks_again_when_the_email_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var existing = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, existing);
        using var browser = fixture.CreateBrowser();

        var model = await ErrorPageAsync(await RegistrationTestData.RegisterAsync(browser, TestData.NewName("carol"), existing + "@example.com", "Carol-123456"));

        Assert.Equal("An account with that e-mail already exists.", model.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Asks_again_when_identity_refuses_the_user()
    {
        using var browser = fixture.CreateBrowser();
        var userName = TestData.NewName("carol");

        var model = await ErrorPageAsync(await RegistrationTestData.RegisterAsync(browser, userName, userName + "@example.com", "abc"));

        Assert.False(string.IsNullOrEmpty(model.GetProperty("error").GetString()));
        Assert.Equal(userName, model.GetProperty("values").GetProperty("username").GetString());
        Assert.Null(await SignIn.SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Asks_to_verify_the_email_first_when_the_server_requires_it()
    {
        await using var factory = RegistrationTestData.WithSettings(fixture, ("IdP:Registration:RequireEmailVerification", "true"));
        using var browser = RegistrationTestData.Browser(factory);
        var userName = TestData.NewName("carol");

        var response = await RegistrationTestData.RegisterAsync(browser, userName, userName + "@example.com", "Carol-123456");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("message", appId);
        Assert.Equal("Check your e-mail", model.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.Get("/api/account/me")).StatusCode);
    }

    [Fact]
    public async Task Returns_404_when_registration_is_disabled()
    {
        await using var factory = RegistrationTestData.WithSettings(fixture, ("IdP:Registration:Enabled", "false"));
        using var browser = RegistrationTestData.Browser(factory);
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/login");

        var response = await browser.PostForm("/register", new Dictionary<string, string>
        {
            [antiforgery.Key] = antiforgery.Value,
            ["username"] = TestData.NewName("carol"),
            ["email"] = "carol@example.com",
            ["password"] = "Carol-123456"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
