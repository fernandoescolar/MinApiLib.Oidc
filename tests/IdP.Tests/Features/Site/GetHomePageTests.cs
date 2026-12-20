// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Site;

public sealed class GetHomePageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Redirects_to_the_account_console()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account", response.Headers.Location?.ToString());
    }
}
