// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class GetApplicationsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_applications_the_user_consented_to()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin, "Orders app");
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await FlowTestData.GrantRememberedConsentAsync(browser, clientId);

        var response = await browser.Get("/api/account/applications");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var application = Assert.Single((await response.Json()).EnumerateArray());
        Assert.Equal(clientId, application.GetProperty("clientId").GetString());
        Assert.Equal("Orders app", application.GetProperty("clientName").GetString());
        Assert.Contains(application.GetProperty("scopes").EnumerateArray(), s => s.GetString() == "orders.read");
    }

    [Fact]
    public async Task Returns_200_with_no_applications_for_a_new_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/api/account/applications");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await response.Json()).EnumerateArray());
    }
}