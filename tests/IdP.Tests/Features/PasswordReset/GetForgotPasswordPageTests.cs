// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.PasswordReset;

public sealed class GetForgotPasswordPageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_form()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/forgot-password");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("forgot-password", appId);
        Assert.False(string.IsNullOrEmpty(Pages.Antiforgery(model).Token));
    }
}
