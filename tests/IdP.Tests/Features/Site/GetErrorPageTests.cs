// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Site;

public sealed class GetErrorPageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_error_of_the_protocol_request()
    {
        using var browser = fixture.CreateBrowser();
        var authorize = await browser.Get("/connect/authorize?client_id=missing&redirect_uri=" + Uri.EscapeDataString(FlowTestData.RedirectUri) + "&response_type=code&scope=openid");
        Assert.Equal(HttpStatusCode.Redirect, authorize.StatusCode);
        var location = authorize.Headers.Location!;
        var absolute = location.IsAbsoluteUri ? location : new Uri(new Uri("http://localhost"), location);
        Assert.Equal("/error", absolute.AbsolutePath);

        var response = await browser.Get(absolute.PathAndQuery);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("error", appId);
        Assert.False(string.IsNullOrEmpty(model.GetProperty("error").GetString()));
        Assert.Equal("Test IdP", model.GetProperty("product").GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("/error")]
    [InlineData("/error?errorId=missing")]
    public async Task Returns_200_with_no_error_when_there_is_none_to_show(string path)
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("error", appId);
        Assert.Equal(JsonValueKind.Null, model.GetProperty("error").ValueKind);
    }
}
