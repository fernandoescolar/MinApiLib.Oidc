// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class PostLogoutFormTests(IdPFixture fixture)
{
    [Fact]
    public async Task Ends_the_session_and_records_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await AccountTestData.PostPageFormAsync(browser, "/logout", "/logout", []);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("logout", appId);
        Assert.False(model.GetProperty("prompt").GetBoolean());
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
        var events = await admin.GetJson($"/api/admin/users/{id}/events");
        Assert.Contains(events.EnumerateArray(), e => e.GetProperty("name").GetString() == "User Logout Success");
    }

    [Fact]
    public async Task Shows_the_signed_out_page_without_a_session()
    {
        using var browser = fixture.CreateBrowser();
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/login");

        var response = await browser.PostForm("/logout", new Dictionary<string, string> { [antiforgery.Key] = antiforgery.Value });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False((await Pages.ReadAsync(response)).Model.GetProperty("prompt").GetBoolean());
    }
}
