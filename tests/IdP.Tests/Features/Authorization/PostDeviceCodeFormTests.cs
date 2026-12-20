// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Authorization;

public sealed class PostDeviceCodeFormTests(IdPFixture fixture)
{
    [Theory]
    [InlineData("abc-12 3", "ABC123")]
    [InlineData("", "")]
    public async Task Redirects_to_the_device_page_with_the_code_normalized(string userCode, string normalized)
    {
        using var browser = fixture.CreateBrowser();
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/login");

        var response = await browser.PostForm("/device", new Dictionary<string, string> { [antiforgery.Key] = antiforgery.Value, ["userCode"] = userCode });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/device?user_code=" + normalized, response.Headers.Location?.ToString());
    }
}
