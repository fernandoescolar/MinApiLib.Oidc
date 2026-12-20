// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Authorization;

public sealed class PostDeviceConsentFormTests(IdPFixture fixture)
{
    private static async Task<HttpResponseMessage> PostAsync(HttpClient browser, string userCode, string button, params string[] scopes)
    {
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/device");
        var form = new List<KeyValuePair<string, string>> { antiforgery, new("userCode", userCode), new("button", button) };
        form.AddRange(scopes.Select(s => new KeyValuePair<string, string>("scopes", s)));
        return await browser.PostFormPairs("/device/consent", form);
    }

    private static async Task<JsonElement> PageAsync(HttpResponseMessage response, string expectedAppId)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal(expectedAppId, appId);
        return model;
    }

    [Fact]
    public async Task Connects_the_device_when_the_user_allows_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateDeviceClientAsync(admin, "Smart TV");
        var (userCode, deviceCode) = await FlowTestData.StartDeviceFlowAsync(fixture, clientId);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var model = await PageAsync(await PostAsync(browser, userCode, "allow", "openid", "profile"), "message");

        Assert.Equal("Device connected", model.GetProperty("title").GetString());
        Assert.Contains("Smart TV", model.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Null(await FlowTestData.PollDeviceTokenAsync(fixture, clientId, deviceCode));
    }

    [Fact]
    public async Task Denies_the_device_when_the_user_says_no()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateDeviceClientAsync(admin);
        var (userCode, deviceCode) = await FlowTestData.StartDeviceFlowAsync(fixture, clientId);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var model = await PageAsync(await PostAsync(browser, userCode, "deny"), "message");

        Assert.Equal("Request denied", model.GetProperty("title").GetString());
        Assert.Equal("access_denied", await FlowTestData.PollDeviceTokenAsync(fixture, clientId, deviceCode));
    }

    [Fact]
    public async Task Asks_again_when_nothing_is_granted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateDeviceClientAsync(admin);
        var (userCode, deviceCode) = await FlowTestData.StartDeviceFlowAsync(fixture, clientId, "orders.read");
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var model = await PageAsync(await PostAsync(browser, userCode, "allow"), "consent");

        Assert.Equal("Choose at least one permission, or deny the request.", model.GetProperty("error").GetString());
        Assert.Equal(userCode.ToUpperInvariant(), model.GetProperty("userCode").GetString());
        Assert.Equal("authorization_pending", await FlowTestData.PollDeviceTokenAsync(fixture, clientId, deviceCode));
    }

    [Fact]
    public async Task Shows_an_error_for_a_code_that_is_not_valid()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var model = await PageAsync(await PostAsync(browser, "000000", "allow", "openid"), "device");

        Assert.Equal("That code is not valid or has expired.", model.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Redirects_to_the_login_page_without_a_session()
    {
        using var browser = fixture.CreateBrowser();
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/login");

        var response = await browser.PostForm("/device/consent", new Dictionary<string, string> { [antiforgery.Key] = antiforgery.Value, ["userCode"] = "123456", ["button"] = "allow" });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?returnUrl=%2Fdevice", response.Headers.Location?.ToString());
    }
}
