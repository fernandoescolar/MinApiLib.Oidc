// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class EnableTotpTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_recovery_codes_and_turns_the_second_factor_on()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var setup = await (await browser.PostRawJson("/api/account/totp/setup", "{}")).Json();
        var code = Totp.Code(setup.GetProperty("sharedKey").GetString()!);

        var response = await browser.PostJson("/api/account/totp/enable", new { code = code[..3] + " " + code[3..] });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(10, (await response.Json()).GetProperty("recoveryCodes").GetArrayLength());
        Assert.True((await browser.GetJson("/api/account/me")).GetProperty("twoFactorEnabled").GetBoolean());
        using var again = fixture.CreateBrowser();
        Assert.Equal("/login/mfa", (await Browser.SignInAsync(again, userName, TestData.Password)).Headers.Location?.ToString());
    }

    [Fact]
    public async Task Returns_400_when_there_is_no_code()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostRawJson("/api/account/totp/enable", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.Code", out _));
    }

    [Fact]
    public async Task Returns_400_and_keeps_it_off_when_the_code_is_wrong()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var setup = await (await browser.PostRawJson("/api/account/totp/setup", "{}")).Json();
        var wrong = ((int.Parse(Totp.Code(setup.GetProperty("sharedKey").GetString()!), System.Globalization.CultureInfo.InvariantCulture) + 500_000) % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);

        var response = await browser.PostJson("/api/account/totp/enable", new { code = wrong });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("code", out _));
        Assert.False((await browser.GetJson("/api/account/me")).GetProperty("twoFactorEnabled").GetBoolean());
    }
}