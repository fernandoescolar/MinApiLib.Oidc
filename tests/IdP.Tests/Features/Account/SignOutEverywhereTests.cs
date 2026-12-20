// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class SignOutEverywhereTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_and_ends_every_session_and_grant_of_the_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        using var other = fixture.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(other, userName, TestData.Password)).StatusCode);
        await FlowTestData.StoreGrantAsync(fixture, id, "some-client");

        var response = await browser.PostRawJson("/api/account/sign-out-everywhere", "{}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/login", (await response.Json()).GetProperty("redirect").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.Get("/api/account/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.Get("/api/account/me")).StatusCode);
        Assert.Equal(0, (await admin.GetJson($"/api/admin/grants?subjectId={id}")).GetProperty("total").GetInt64());
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }
}