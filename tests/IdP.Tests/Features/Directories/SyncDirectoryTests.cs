// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class SyncDirectoryTests(IdPFixture fixture, OpenLdapFixture ldap)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Disables_the_users_that_leave_and_enables_them_when_they_are_back()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["user10", "user11"]);
        using var browser = await SignedInAsync("user10");
        using var other = await SignedInAsync("user11");
        Assert.Equal((0, 0), Counts(await data.SyncAsync(alias)));

        await data.UpdateAsync(alias, new { userFilter = DirectoryTestData.Filter("user11") });
        Assert.Equal((0, 1), Counts(await data.SyncAsync(alias)));

        Assert.False((await FindAsync("user10")).Enabled);
        Assert.True((await FindAsync("user11")).Enabled);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.Get("/api/account/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await other.Get("/api/account/me")).StatusCode);
        Assert.Contains("Invalid", await DirectoryTestData.SignInAsync(browser, "user10", DirectoryTestData.Password("user10")), StringComparison.Ordinal);

        await data.UpdateAsync(alias, new { userFilter = DirectoryTestData.Filter("user10", "user11") });
        Assert.Equal((1, 0), Counts(await data.SyncAsync(alias)));
        Assert.True((await FindAsync("user10")).Enabled);
    }

    [Fact]
    public async Task A_user_that_is_back_can_sign_in_before_the_next_synchronization()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["user20", "user21"]);
        (await SignedInAsync("user20")).Dispose();
        await data.UpdateAsync(alias, new { userFilter = DirectoryTestData.Filter("user21") });
        Assert.Equal((0, 1), Counts(await data.SyncAsync(alias)));

        await data.UpdateAsync(alias, new { userFilter = DirectoryTestData.Filter("user20", "user21") });

        (await SignedInAsync("user20")).Dispose();
        Assert.True((await FindAsync("user20")).Enabled);
    }

    [Fact]
    public async Task The_one_an_administrator_disabled_stays_disabled()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["user13"]);
        (await SignedInAsync("user13")).Dispose();
        var user = await FindAsync("user13");
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson("/api/admin/users/" + user.Id, new { enabled = false })).StatusCode);

        await data.SyncAsync(alias);

        Assert.False((await FindAsync("user13")).Enabled);
        using var browser = fixture.CreateBrowser();
        Assert.StartsWith("Invalid user name or password.", await DirectoryTestData.SignInAsync(browser, "user13", DirectoryTestData.Password("user13")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_search_without_users_disables_nobody()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["user18"]);
        (await SignedInAsync("user18")).Dispose();
        await data.UpdateAsync(alias, new { userFilter = DirectoryTestData.Filter("nobody") });

        var sync = await data.SyncAsync(alias);

        Assert.Contains("nobody was disabled", sync.GetProperty("error").GetString(), StringComparison.Ordinal);
        Assert.True((await FindAsync("user18")).Enabled);
        Assert.Equal(sync.GetProperty("error").GetString(), (await admin.GetJson("/api/admin/directories/" + alias)).GetProperty("lastSync").GetProperty("error").GetString());
    }

    [Fact]
    public async Task Runs_on_its_own_when_it_is_time()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["user12", "user22"], b => b["syncIntervalMinutes"] = 60);
        (await SignedInAsync("user12")).Dispose();
        (await SignedInAsync("user22")).Dispose();
        var service = fixture.Factory.Services.GetRequiredService<DirectorySyncService>();
        await service.RunDueAsync(Ct);
        await ldap.ModifyAsync($"dn: {OpenLdapFixture.UserDn("user12")}\nchangetype: modify\nreplace: sn\nsn: Changed\n");
        await data.UpdateAsync(alias, new { userFilter = DirectoryTestData.Filter("user12") });

        await service.RunDueAsync(Ct);
        Assert.Equal("Number 12", (await FindAsync("user12")).LastName);

        var last = (await fixture.Db.DirectorySyncs.FindAsync(s => s.Alias == alias, Ct))!;
        last.StartedAt = last.StartedAt.AddHours(-2);
        await fixture.Db.DirectorySyncs.ReplaceAsync(last, Ct);
        await service.RunDueAsync(Ct);

        Assert.Equal("Changed", (await FindAsync("user12")).LastName);
        Assert.False((await FindAsync("user22")).Enabled);
    }

    [Fact]
    public async Task Answers_404_without_a_directory()
    {
        using var admin = await Browser.AdminAsync(fixture);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostJson("/api/admin/directories/missing/actions/sync", new { })).StatusCode);
    }

    private static (int Updated, int Disabled) Counts(JsonElement sync)
    {
        Assert.Equal(JsonValueKind.Null, sync.GetProperty("error").ValueKind);
        return (sync.GetProperty("updated").GetInt32(), sync.GetProperty("disabled").GetInt32());
    }

    private async Task<HttpClient> SignedInAsync(string uid)
    {
        var browser = fixture.CreateBrowser();
        Assert.Null(await DirectoryTestData.SignInAsync(browser, uid, DirectoryTestData.Password(uid)));
        return browser;
    }

    private async Task<IdPUser> FindAsync(string uid) => (await fixture.Db.Users.FindAsync(u => u.UserName == uid, Ct))!;
}
