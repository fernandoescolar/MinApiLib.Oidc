// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class RemovePasskeyTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_passkey_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var passkeyId = await TestData.AddPasskeyAsync(fixture, id);

        var response = await browser.Delete($"/api/account/passkeys/{passkeyId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await browser.GetJson("/api/account/me")).GetProperty("passkeys").EnumerateArray());
    }

    [Theory]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("not-base64url!")]
    public async Task Returns_404_when_the_user_has_no_such_passkey(string passkeyId)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await TestData.AddPasskeyAsync(fixture, id);

        var response = await browser.Delete($"/api/account/passkeys/{Uri.EscapeDataString(passkeyId)}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single((await browser.GetJson("/api/account/me")).GetProperty("passkeys").EnumerateArray());
    }

    [Fact]
    public async Task Returns_404_for_the_passkey_of_another_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var otherId = await TestData.CreateUserAsync(admin, TestData.NewName("other"));
        var passkeyId = await TestData.AddPasskeyAsync(fixture, otherId);

        var response = await browser.Delete($"/api/account/passkeys/{passkeyId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single((await AccountTestData.FindUserAsync(fixture, otherId)).Passkeys);
    }
}