// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class UnlinkAccountTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_account_is_unlinked()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await TestData.AddLoginAsync(fixture, id, "corp");

        var response = await browser.Delete("/api/account/external/corp");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await browser.GetJson("/api/account/me")).GetProperty("logins").EnumerateArray());
        var events = await admin.GetJson($"/api/admin/users/{id}/events");
        Assert.Contains(events.EnumerateArray(), e => e.GetProperty("name").GetString() == "External account unlinked");
    }

    [Fact]
    public async Task Unlinks_the_last_account_of_a_user_with_a_passkey()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await TestData.AddLoginAsync(fixture, id, "corp");
        await TestData.AddPasskeyAsync(fixture, id);
        await AccountTestData.RemovePasswordAsync(fixture, id);

        var response = await browser.Delete("/api/account/external/corp");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_and_keeps_the_only_way_to_sign_in()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await TestData.AddLoginAsync(fixture, id, "corp");
        await AccountTestData.RemovePasswordAsync(fixture, id);

        var response = await browser.Delete("/api/account/external/corp");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Set a password or add a passkey first", await response.Text(), StringComparison.Ordinal);
        Assert.Single((await AccountTestData.FindUserAsync(fixture, id)).Logins);
    }
}