// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Setup;

public sealed class PostSetupFormTests(IdPFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creates_the_administrator_signs_them_in_and_ends_the_setup()
    {
        await using var host = new SetupHost(fixture);
        using var browser = host.CreateBrowser();

        // As people type it.
        var code = await CodeAsync(host, browser);
        var response = await SetupHost.PostAsync(browser, " " + code.ToLowerInvariant().Replace("-", " ", StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/admin", response.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.OK, (await browser.Get("/api/admin/users")).StatusCode);
        var admin = await host.Db.Users.FindAsync(u => u.UserName == "root", Ct);
        Assert.Equal(["admin"], admin!.Roles);
        Assert.Equal("root@example.com", admin.Email);
        Assert.Equal(0, await host.Db.SetupCodes.CountAsync(c => true, Ct));
        Assert.Equal(HttpStatusCode.NotFound, (await browser.Get("/setup")).StatusCode);
        using var other = host.CreateBrowser();
        Assert.Equal(HttpStatusCode.OK, (await other.Get("/login")).StatusCode);
    }

    [Fact]
    public async Task The_code_is_stored_hashed()
    {
        await using var host = new SetupHost(fixture);
        using var browser = host.CreateBrowser();
        var code = await CodeAsync(host, browser);

        var stored = Assert.Single(await host.Db.SetupCodes.ListAsync(codes => codes, Ct));

        Assert.Equal(Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(code.Replace("-", "", StringComparison.Ordinal)))), stored.Hash);
    }

    [Fact]
    public async Task A_user_that_identity_refuses_does_not_spend_the_code()
    {
        await using var host = new SetupHost(fixture);
        using var browser = host.CreateBrowser();
        var code = await CodeAsync(host, browser);

        Assert.Contains("at least 8", await SetupHost.ErrorAsync(await SetupHost.PostAsync(browser, code, password: "short")), StringComparison.Ordinal);
        Assert.Contains("do not match", await SetupHost.ErrorAsync(await SetupHost.PostAsync(browser, code, confirm: "Other-123456")), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.Redirect, (await SetupHost.PostAsync(browser, code)).StatusCode);
    }

    [Fact]
    public async Task One_code_creates_one_administrator()
    {
        await using var host = new SetupHost(fixture);
        using var browser = host.CreateBrowser();
        var code = await CodeAsync(host, browser);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(async i =>
        {
            using var each = host.CreateBrowser();
            return await SetupHost.PostAsync(each, code, userName: "root" + i);
        }));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Redirect);
        Assert.Equal(1, await host.Db.Users.CountAsync(u => u.Roles.Contains("admin"), Ct));
    }

    [Fact]
    public async Task Too_many_wrong_codes_are_stopped_even_with_the_right_one_for_a_while()
    {
        await using var host = new SetupHost(fixture);
        using var browser = host.CreateBrowser();
        var code = await CodeAsync(host, browser);
        for (var i = 0; i < SetupAttempts.PerAddress; i++)
        {
            Assert.Contains("not right", await SetupHost.ErrorAsync(await SetupHost.PostAsync(browser, "AAAA-AAAA-AAAA")), StringComparison.Ordinal);
        }

        Assert.Contains("Too many", await SetupHost.ErrorAsync(await SetupHost.PostAsync(browser, code)), StringComparison.Ordinal);

        host.Clock.Ahead = TimeSpan.FromMinutes(16);
        Assert.Equal(HttpStatusCode.Redirect, (await SetupHost.PostAsync(browser, code)).StatusCode);
    }

    [Fact]
    public void The_total_is_limited_whatever_the_address_says()
    {
        var attempts = new SetupAttempts(TimeProvider.System);

        Assert.All(Enumerable.Range(0, SetupAttempts.Total), i => Assert.True(attempts.TryBegin("10.0.0." + i)));
        Assert.False(attempts.TryBegin("10.0.1.1"));
        attempts.Forgive("10.0.0.1");
        Assert.True(attempts.TryBegin("10.0.1.1"));
    }

    [Fact]
    public async Task The_configuration_can_fix_the_code()
    {
        await using var host = new SetupHost(fixture, ("IdP:Setup:Code", "from-the-operator"));
        using var browser = host.CreateBrowser();
        await browser.Get("/setup");
        Assert.Empty(host.Log.Codes);

        Assert.Contains("not right", await SetupHost.ErrorAsync(await SetupHost.PostAsync(browser, "FROM-THE-OPERATOR")), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, (await SetupHost.PostAsync(browser, "from-the-operator")).StatusCode);
    }

    [Fact]
    public async Task A_short_configured_code_stops_the_server()
    {
        await using var host = new SetupHost(fixture, ("IdP:Setup:Code", "1234"));

        Assert.Contains("IdP:Setup:Code", Assert.Throws<InvalidOperationException>(host.CreateBrowser).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_404_once_there_is_an_administrator()
    {
        using var browser = fixture.CreateBrowser();
        var field = await AccountTestData.AntiforgeryFieldAsync(browser, "/login");

        var response = await browser.PostForm("/setup", new Dictionary<string, string> { [field.Key] = field.Value, ["code"] = "x" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<string> CodeAsync(SetupHost host, HttpClient browser)
    {
        await browser.Get("/setup");
        return Assert.Single(host.Log.Codes);
    }
}
