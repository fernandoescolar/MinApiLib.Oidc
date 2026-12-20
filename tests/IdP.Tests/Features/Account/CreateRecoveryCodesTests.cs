// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class CreateRecoveryCodesTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_ten_new_codes_that_replace_the_old_ones()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var (_, oldCodes) = await AccountTestData.EnableTotpAsync(browser);

        var response = await browser.PostRawJson("/api/account/recovery-codes", "{}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var codes = (await response.Json()).GetProperty("recoveryCodes").EnumerateArray().Select(c => c.GetString()).ToList();
        Assert.Equal(10, codes.Count);
        Assert.Empty(codes.Intersect(oldCodes));
        Assert.Equal(10, (await browser.GetJson("/api/account/me")).GetProperty("recoveryCodesLeft").GetInt32());
    }

    [Fact]
    public async Task Returns_400_without_an_authenticator_app()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostRawJson("/api/account/recovery-codes", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("authenticator app", await response.Text(), StringComparison.Ordinal);
    }
}