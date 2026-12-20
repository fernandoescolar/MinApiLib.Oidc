// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>An administrator that stops being one loses the power at once, in every session and with every token it has.</summary>
public sealed class LostPrivilegesTests(IdPFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task AssertPowerlessAsync(HttpClient browser, HttpClient api)
    {
        var name = Features.TestData.NewName("stolen");
        Assert.Contains((await browser.Get("/api/admin/users")).StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
        Assert.Contains((await browser.PostJson("/api/admin/roles", new { name })).StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
        Assert.Contains((await api.Get("/api/admin/users")).StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
        Assert.Contains((await api.PostJson("/api/admin/roles", new { name })).StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Get("/scim/v2/Users")).StatusCode);
        Assert.False(await fixture.Db.Roles.AnyAsync(r => r.Name == name, Ct));
        var console = await browser.Get("/admin");
        Assert.True(console.StatusCode == HttpStatusCode.Redirect || (await Pages.ReadAsync(console)).AppId == "message", "The administration console opened.");
    }

    [Fact]
    public async Task When_the_role_is_removed()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await SecurityTestData.AdministratorAsync(fixture, admin);
        using var _ = browser;
        using var api = SecurityTestData.Bearer(fixture, (await SecurityTestData.TokensAsync(fixture, admin, browser)).AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await api.Get("/api/admin/users")).StatusCode);

        await SecurityTestData.SetRolesAsync(admin, id);

        await AssertPowerlessAsync(browser, api);
    }

    [Theory]
    [InlineData("member")]
    [InlineData("roles")]
    [InlineData("group")]
    public async Task When_the_group_that_gave_the_role_does_not_any_more(string how)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var groupId = await SecurityTestData.AdministratorsGroupAsync(admin);
        var (browser, id, _) = await SecurityTestData.AdministratorAsync(fixture, admin);
        using var _ = browser;
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostJson($"/api/admin/groups/{groupId}/members", new { userId = id })).StatusCode);
        await SecurityTestData.SetRolesAsync(admin, id);
        Assert.Equal(HttpStatusCode.OK, (await browser.Get("/api/admin/users")).StatusCode);
        using var api = SecurityTestData.Bearer(fixture, (await SecurityTestData.TokensAsync(fixture, admin, browser)).AccessToken);

        var change = how switch
        {
            "member" => await admin.Delete($"/api/admin/groups/{groupId}/members/{id}"),
            "roles" => await admin.PutJson($"/api/admin/groups/{groupId}", new { name = Features.TestData.NewName("demoted"), roles = Array.Empty<string>() }),
            _ => await admin.Delete($"/api/admin/groups/{groupId}")
        };
        Assert.True(change.IsSuccessStatusCode);

        await AssertPowerlessAsync(browser, api);
    }

    [Fact]
    public async Task When_the_account_is_disabled_or_deleted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (disabled, disabledId, _) = await SecurityTestData.AdministratorAsync(fixture, admin);
        var (deleted, deletedId, _) = await SecurityTestData.AdministratorAsync(fixture, admin);
        using var a = disabled;
        using var b = deleted;
        using var disabledApi = SecurityTestData.Bearer(fixture, (await SecurityTestData.TokensAsync(fixture, admin, disabled)).AccessToken);
        using var deletedApi = SecurityTestData.Bearer(fixture, (await SecurityTestData.TokensAsync(fixture, admin, deleted)).AccessToken);

        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{disabledId}", new { enabled = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.Delete($"/api/admin/users/{deletedId}")).StatusCode);

        await AssertPowerlessAsync(disabled, disabledApi);
        await AssertPowerlessAsync(deleted, deletedApi);
    }

    [Fact]
    public async Task A_refreshed_token_does_not_keep_the_role()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await SecurityTestData.AdministratorAsync(fixture, admin);
        using var _ = browser;
        var tokens = await SecurityTestData.TokensAsync(fixture, admin, browser);
        Assert.Equal("admin", SecurityTestData.Claims(tokens.AccessToken).GetProperty("role").GetString());

        await SecurityTestData.SetRolesAsync(admin, id);
        var refreshed = await SecurityTestData.RefreshAsync(fixture, tokens);

        // The other applications read the role in the token.
        if (refreshed.IsSuccessStatusCode)
        {
            Assert.False(SecurityTestData.Claims((await refreshed.Json()).GetProperty("access_token").GetString()!).TryGetProperty("role", out var _));
        }
    }

    [Fact]
    public async Task An_administrator_cannot_disable_itself()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await SecurityTestData.AdministratorAsync(fixture, admin);
        using var _ = browser;

        var response = await browser.PutJson($"/api/admin/users/{id}", new { enabled = false });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await Features.AccountTestData.FindUserAsync(fixture, id)).Enabled);
    }
}
