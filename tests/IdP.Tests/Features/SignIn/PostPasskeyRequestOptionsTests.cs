// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class PostPasskeyRequestOptionsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_request_options_for_any_passkey()
    {
        using var browser = fixture.CreateBrowser();
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/login");

        var response = await browser.PostForm("/login/passkey/options", new Dictionary<string, string> { [antiforgery.Key] = antiforgery.Value });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var options = await response.Json();
        Assert.False(string.IsNullOrEmpty(options.GetProperty("challenge").GetString()));
        Assert.False(options.TryGetProperty("allowCredentials", out var allowed) && allowed.GetArrayLength() > 0);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("idp.passkey.assertion=", StringComparison.Ordinal));
    }
}
