// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.PasswordReset;

public sealed class PostForgotPasswordFormTests(IdPFixture fixture)
{
    private static async Task AssertCheckYourEmailAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("message", appId);
        Assert.Equal("Check your e-mail", model.GetProperty("title").GetString());
        Assert.False(model.GetProperty("error").GetBoolean());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Answers_check_your_email_for_an_account(bool byEmail)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, userName);
        using var browser = fixture.CreateBrowser();

        var response = await AccountTestData.PostPageFormAsync(browser, "/forgot-password", "/forgot-password", new Dictionary<string, string> { ["email"] = byEmail ? $" {userName}@example.com " : userName });

        await AssertCheckYourEmailAsync(response);
    }

    [Theory]
    [InlineData("nobody@example.com")]
    [InlineData("")]
    public async Task Answers_the_same_when_there_is_no_such_account(string email)
    {
        using var browser = fixture.CreateBrowser();

        var response = await AccountTestData.PostPageFormAsync(browser, "/forgot-password", "/forgot-password", new Dictionary<string, string> { ["email"] = email });

        await AssertCheckYourEmailAsync(response);
    }
}
