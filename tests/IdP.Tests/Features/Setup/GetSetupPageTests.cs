// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Setup;

public sealed class GetSetupPageTests(IdPFixture fixture)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/login")]
    [InlineData("/admin")]
    [InlineData("/connect/authorize?client_id=x")]
    public async Task Every_page_leads_to_it_while_there_is_no_administrator(string path)
    {
        await using var host = new SetupHost(fixture);
        using var browser = host.CreateBrowser();

        var response = await browser.Get(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/setup", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Apis_and_health_go_on()
    {
        await using var host = new SetupHost(fixture);
        using var client = host.CreateBrowser();
        client.DefaultRequestHeaders.Accept.Clear();

        Assert.Equal(HttpStatusCode.OK, (await client.Get("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.Get("/.well-known/openid-configuration")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Get("/api/admin/users")).StatusCode);
    }

    [Fact]
    public async Task Shows_the_form_without_the_code()
    {
        await using var host = new SetupHost(fixture);
        using var browser = host.CreateBrowser();

        var response = await browser.Get("/setup");

        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("setup", appId);
        Assert.Equal("admin", model.GetProperty("username").GetString());
        Assert.True(model.GetProperty("codeInLog").GetBoolean());
        Assert.DoesNotContain(Assert.Single(host.Log.Codes), model.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Writes_another_code_to_the_log_only_when_the_last_one_expired()
    {
        await using var host = new SetupHost(fixture);
        using var browser = host.CreateBrowser();
        await browser.Get("/setup");
        Assert.Single(host.Log.Codes);

        host.Clock.Ahead = TimeSpan.FromMinutes(61);
        await browser.Get("/setup");

        Assert.Equal(2, host.Log.Codes.Distinct().Count());
        Assert.Contains("expired", await SetupHost.ErrorAsync(await SetupHost.PostAsync(browser, host.Log.Codes[0])), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, (await SetupHost.PostAsync(browser, host.Log.Codes[1])).StatusCode);
    }

    [Fact]
    public async Task Does_not_exist_once_there_is_an_administrator()
    {
        using var browser = fixture.CreateBrowser();

        Assert.Equal(HttpStatusCode.NotFound, (await browser.Get("/setup")).StatusCode);
    }

    [Fact]
    public async Task A_configured_password_that_identity_refuses_leaves_the_setup_code()
    {
        await using var host = new SetupHost(fixture, ("IdP:Admin:Password", "short"));
        using var browser = host.CreateBrowser();

        Assert.Equal(HttpStatusCode.OK, (await browser.Get("/setup")).StatusCode);
        Assert.Single(host.Log.Codes);
    }
}
