// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>A user reads and changes only its own account, whatever it puts in the request.</summary>
public sealed class AccountIsolationTests(IdPFixture fixture)
{
    [Fact]
    public async Task A_user_cannot_touch_the_passkeys_logins_and_applications_of_another()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (attacker, _, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        var (victim, victimId, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var a = attacker;
        using var v = victim;
        var passkey = await Features.TestData.AddPasskeyAsync(fixture, victimId, "Victim's key");
        await Features.TestData.AddLoginAsync(fixture, victimId, "corporate");
        var clientId = await Features.FlowTestData.CreateConsentClientAsync(admin);
        await Features.FlowTestData.GrantRememberedConsentAsync(victim, clientId);

        Assert.Equal(HttpStatusCode.NotFound, (await attacker.PutJson($"/api/account/passkeys/{passkey}", new { name = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await attacker.Delete($"/api/account/passkeys/{passkey}")).StatusCode);
        await attacker.Delete("/api/account/external/corporate");
        await attacker.Delete($"/api/account/applications/{clientId}");

        var user = await Features.AccountTestData.FindUserAsync(fixture, victimId);
        Assert.Equal("Victim's key", Assert.Single(user.Passkeys).Name);
        Assert.Single(user.Logins);
        Assert.Contains(clientId, await (await victim.Get("/api/account/applications")).Text(), StringComparison.Ordinal);
        Assert.DoesNotContain(clientId, await (await attacker.Get("/api/account/applications")).Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_user_cannot_change_who_it_is_with_extra_fields()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (attacker, id, userName) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = attacker;
        var victim = await Features.TestData.CreateUserAsync(admin, Features.TestData.NewName("victim"));
        var groupId = await SecurityTestData.AdministratorsGroupAsync(admin);

        var response = await attacker.PutJson("/api/account/profile", new
        {
            id = victim, userId = victim, userName = "admin", firstName = "Eve", roles = new[] { "admin" }, groups = new[] { groupId }, emailConfirmed = true, enabled = true, directory = "x",
            claims = new[] { new { type = "role", value = "admin" } }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await Features.AccountTestData.FindUserAsync(fixture, id);
        Assert.Equal("Eve", user.FirstName);
        Assert.Equal(userName, user.UserName);
        Assert.Empty(user.Roles);
        Assert.Empty(user.Groups);
        Assert.Empty(user.Claims);
        Assert.False(user.EmailConfirmed);
        Assert.Null(user.Directory);
        Assert.Null((await Features.AccountTestData.FindUserAsync(fixture, victim)).FirstName);
    }

    [Fact]
    public async Task A_user_sees_only_its_own_activity()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (attacker, _, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        var (victim, _, victimName) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var a = attacker;
        using var v = victim;

        var events = await attacker.Get("/api/account/events");

        Assert.Equal(HttpStatusCode.OK, events.StatusCode);
        Assert.DoesNotContain(victimName, await events.Text(), StringComparison.Ordinal);
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient browser, string userName, string email)
        => Features.AccountTestData.PostPageFormAsync(browser, "/register", "/register", new()
        {
            ["username"] = userName, ["email"] = email, ["password"] = Features.TestData.Password, ["roles"] = "admin", ["emailConfirmed"] = "true"
        });

    [Fact]
    public async Task Registering_gives_no_role_and_cannot_take_the_name_or_the_address_of_another()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var victim = Features.TestData.NewName("victim");
        await Features.TestData.CreateUserAsync(admin, victim);
        using var browser = fixture.CreateBrowser();
        var name = Features.TestData.NewName("eve");

        // A user name that is the address of another would be found first when its owner signs in.
        Assert.Equal(HttpStatusCode.OK, (await RegisterAsync(browser, victim, name + "@example.com")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RegisterAsync(browser, name, victim.ToUpperInvariant() + "@example.com")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RegisterAsync(browser, victim + "@example.com", name + "@example.com")).StatusCode);

        Assert.Equal(HttpStatusCode.Redirect, (await RegisterAsync(browser, name, name + "@example.com")).StatusCode);
        var user = (await fixture.Db.Users.FindAsync(u => u.UserName == name, TestContext.Current.CancellationToken))!;
        Assert.Empty(user.Roles);
        Assert.False(user.EmailConfirmed);
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.Get("/api/admin/users")).StatusCode);
    }
}
