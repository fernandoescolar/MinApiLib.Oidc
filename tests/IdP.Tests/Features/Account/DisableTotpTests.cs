// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class DisableTotpTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_user_signs_in_with_the_password_alone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await AccountTestData.EnableTotpAsync(browser);

        var response = await browser.Delete("/api/account/totp");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var me = await browser.GetJson("/api/account/me");
        Assert.False(me.GetProperty("twoFactorEnabled").GetBoolean());
        Assert.Equal(0, me.GetProperty("recoveryCodesLeft").GetInt32());
        Assert.Null((await AccountTestData.FindUserAsync(fixture, id)).AuthenticatorKey);
        using var again = fixture.CreateBrowser();
        Assert.Equal("/account", (await Browser.SignInAsync(again, userName, TestData.Password)).Headers.Location?.ToString());
    }
}