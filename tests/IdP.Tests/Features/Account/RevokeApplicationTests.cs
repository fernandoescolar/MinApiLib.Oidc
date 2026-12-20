// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class RevokeApplicationTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_application_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await FlowTestData.GrantRememberedConsentAsync(browser, clientId);

        var response = await browser.Delete($"/api/account/applications/{clientId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await browser.GetJson("/api/account/applications")).EnumerateArray());
        var events = await admin.GetJson($"/api/admin/users/{id}/events");
        Assert.Contains(events.EnumerateArray(), e => e.GetProperty("name").GetString() == "Application access revoked");
        // The next authorization asks for consent again.
        Assert.NotNull(await FlowTestData.ConsentReturnUrlAsync(browser, clientId));
    }

    [Fact]
    public async Task Returns_204_for_an_application_without_consent()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Delete("/api/account/applications/missing");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}