// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class SendEmailVerificationTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_for_an_address_not_verified_yet()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostRawJson("/api/account/email/resend-verification", "{}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_address_is_verified()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostRawJson($"/api/admin/users/{id}/actions/confirm-email", "{}")).StatusCode);
        // Confirming changes the security stamp: sign in again.
        using var again = fixture.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(again, (await AccountTestData.FindUserAsync(fixture, id)).UserName, TestData.Password)).StatusCode);
        await Browser.AddAntiforgeryHeaderAsync(again, "/account");

        var response = await again.PostRawJson("/api/account/email/resend-verification", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("no e-mail to verify", await response.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_400_when_there_is_no_address()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, userName, withEmail: false);
        using var browser = fixture.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(browser, userName, TestData.Password)).StatusCode);
        await Browser.AddAntiforgeryHeaderAsync(browser, "/account");

        var response = await browser.PostRawJson("/api/account/email/resend-verification", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}