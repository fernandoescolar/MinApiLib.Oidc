// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Authorization;

public sealed class GetDevicePageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_consent_for_the_device()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateDeviceClientAsync(admin, "Smart TV");
        var (userCode, _) = await FlowTestData.StartDeviceFlowAsync(fixture, clientId);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/device?user_code=" + Uri.EscapeDataString(userCode.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("consent", appId);
        Assert.Equal(userCode.ToUpperInvariant(), model.GetProperty("userCode").GetString());
        Assert.Equal("Smart TV", model.GetProperty("client").GetProperty("name").GetString());
        Assert.Equal(string.Empty, model.GetProperty("returnUrl").GetString());
    }

    [Fact]
    public async Task Returns_200_with_the_code_form_without_a_code()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/device");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("device", appId);
        Assert.Equal(JsonValueKind.Null, model.GetProperty("error").ValueKind);
    }

    [Fact]
    public async Task Shows_an_error_for_a_code_that_is_not_valid()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/device?user_code=000-000");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("device", appId);
        Assert.Equal("That code is not valid or has expired.", model.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Redirects_to_the_login_page_without_a_session()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/device?user_code=123456");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?returnUrl=" + Uri.EscapeDataString("/device?user_code=123456"), response.Headers.Location?.ToString());
    }
}
