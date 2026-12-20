// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.PasswordReset;

public sealed class GetResetPasswordPageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_form_for_the_link()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/reset-password?userId=u-1&token=t%2B1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("reset-password", appId);
        Assert.Equal("u-1", model.GetProperty("userId").GetString());
        Assert.Equal("t+1", model.GetProperty("token").GetString());
        Assert.Equal(JsonValueKind.Null, model.GetProperty("error").ValueKind);
    }

    [Theory]
    [InlineData("/reset-password")]
    [InlineData("/reset-password?userId=u-1")]
    [InlineData("/reset-password?token=t")]
    public async Task Shows_an_invalid_link_without_the_user_or_the_token(string path)
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("message", appId);
        Assert.Equal("Invalid link", model.GetProperty("title").GetString());
        Assert.True(model.GetProperty("error").GetBoolean());
    }
}
