// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class SetUpTotpTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_a_new_key_and_its_uri()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostRawJson("/api/account/totp/setup", "{}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var setup = await response.Json();
        var sharedKey = setup.GetProperty("sharedKey").GetString()!;
        Assert.Matches("^[a-z2-7]{4}( [a-z2-7]{1,4})+$", sharedKey);
        var uri = setup.GetProperty("authenticatorUri").GetString()!;
        Assert.StartsWith("otpauth://totp/Test%20IdP:" + userName, uri, StringComparison.Ordinal);
        Assert.Contains("example.com?secret=", uri, StringComparison.Ordinal);
        Assert.Contains("secret=" + sharedKey.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant() + "&issuer=Test%20IdP", uri, StringComparison.Ordinal);
        Assert.False((await browser.GetJson("/api/account/me")).GetProperty("twoFactorEnabled").GetBoolean());
    }

    [Fact]
    public async Task Gives_a_different_key_each_time()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var first = await (await browser.PostRawJson("/api/account/totp/setup", "{}")).Json();
        var second = await (await browser.PostRawJson("/api/account/totp/setup", "{}")).Json();

        Assert.NotEqual(first.GetProperty("sharedKey").GetString(), second.GetProperty("sharedKey").GetString());
    }
}