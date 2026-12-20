// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class DirectorySignInTests(IdPFixture fixture, OpenLdapFixture ldap)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_first_sign_in_creates_the_account_without_a_password()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var admins = await CreateGroupAsync(admin);
        var staff = await CreateGroupAsync(admin);
        var alias = await data.CreateAsync(["user01"], b => b["groups"] = new[]
        {
            new { dn = "cn=admins,ou=groups," + OpenLdapFixture.BaseDn, groupId = admins },
            new { dn = "cn=missing,ou=groups," + OpenLdapFixture.BaseDn, groupId = staff }
        });
        using var browser = fixture.CreateBrowser();

        Assert.Null(await SignInAsync(browser, "user01"));

        var user = await FindAsync("user01");
        Assert.Equal((alias, "user01@example.org", true, "User", "Number 1", "555001"), (user.Directory, user.Email, user.EmailConfirmed, user.FirstName, user.LastName, user.PhoneNumber));
        Assert.True(Guid.TryParse(user.DirectoryId, out _));
        Assert.Null(user.PasswordHash);
        Assert.Equal("Tester", user.Attributes["job"]);
        Assert.Equal([admins], user.Groups);
        var profile = await browser.GetJson("/api/account/me");
        Assert.Equal("user01", profile.GetProperty("userName").GetString());
    }

    [Fact]
    public async Task The_next_ones_copy_what_changed_even_the_name()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var given = await CreateGroupAsync(admin);
        await data.CreateAsync(["user05", "renamed05"], b => b["userFilter"] = "(|(uid=user05)(uid=renamed05))");
        Assert.Null(await SignInAsync(fixture, "user05"));
        var id = (await FindAsync("user05")).Id;
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson("/api/admin/users/" + id, new { groups = new[] { given } })).StatusCode);

        await ldap.ModifyAsync($"dn: {OpenLdapFixture.UserDn("user05")}\nchangetype: modify\nreplace: mail\nmail: new05@example.org\n-\ndelete: telephoneNumber\n\ndn: {OpenLdapFixture.UserDn("user05")}\nchangetype: modrdn\nnewrdn: uid=renamed05\ndeleteoldrdn: 1\n");
        Assert.Null(await DirectoryTestData.SignInAsync(fixture, "renamed05", DirectoryTestData.Password("user05")));

        var user = await AccountTestData.FindUserAsync(fixture, id);
        Assert.Equal(("renamed05", "new05@example.org", null), (user.UserName, user.Email, user.PhoneNumber));
        Assert.Equal([given], user.Groups);
    }

    [Fact]
    public async Task Works_with_the_e_mail_and_at_the_same_time_from_two_browsers()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        await data.CreateAsync(["user08", "user17"]);

        Assert.Null(await DirectoryTestData.SignInAsync(fixture, "user08@example.org", DirectoryTestData.Password("user08")));
        Assert.Equal([null, null], await Task.WhenAll(SignInAsync(fixture, "user17"), SignInAsync(fixture, "user17")));

        Assert.Equal(1, await fixture.Db.Users.CountAsync(u => u.UserName == "user17", Ct));
    }

    [Fact]
    public async Task Wrong_passwords_lock_the_user_with_and_without_an_account()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        await data.CreateAsync(["user03", "user04"]);
        Assert.Null(await SignInAsync(fixture, "user04"));

        foreach (var uid in new[] { "user03", "user04" })
        {
            for (var i = 0; i < 5; i++)
            {
                Assert.Contains("Invalid", await DirectoryTestData.SignInAsync(fixture, uid, "wrong"), StringComparison.Ordinal);
            }

            Assert.Contains("locked", await SignInAsync(fixture, uid), StringComparison.Ordinal);
        }

        Assert.False(await fixture.Db.Users.AnyAsync(u => u.UserName == "user03", Ct));
    }

    [Fact]
    public async Task A_local_account_with_the_same_name_is_not_taken_over()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        await data.CreateAsync(["user07"]);
        var id = await TestData.CreateUserAsync(admin, "user07", withEmail: false);

        Assert.Contains("Invalid", await SignInAsync(fixture, "user07"), StringComparison.Ordinal);
        Assert.Contains("could not be created", await DirectoryTestData.SignInAsync(fixture, "user07@example.org", DirectoryTestData.Password("user07")), StringComparison.Ordinal);

        Assert.Null((await AccountTestData.FindUserAsync(fixture, id)).Directory);
        Assert.Null(await DirectoryTestData.SignInAsync(fixture, "user07", TestData.Password));
    }

    [Fact]
    public async Task The_second_factor_goes_on_working()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        await data.CreateAsync(["user15"]);
        using var browser = fixture.CreateBrowser();
        Assert.Null(await SignInAsync(browser, "user15"));
        await Browser.AddAntiforgeryHeaderAsync(browser, "/account");
        await AccountTestData.EnableTotpAsync(browser);

        using var other = fixture.CreateBrowser();
        var response = await Browser.SignInAsync(other, "user15", DirectoryTestData.Password("user15"));

        Assert.Equal("/login/mfa", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task The_password_and_the_profile_are_changed_in_the_directory()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["user09"]);
        using var browser = fixture.CreateBrowser();
        Assert.Null(await SignInAsync(browser, "user09"));
        await Browser.AddAntiforgeryHeaderAsync(browser, "/account");
        var id = (await FindAsync("user09")).Id;

        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostJson("/api/account/password", new { newPassword = TestData.Password })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutJson("/api/account/profile", new { firstName = "Other", lastName = "Number 9", email = "user09@example.org", phoneNumber = "555009" })).StatusCode);
        var saved = await browser.PutJson("/api/account/profile", new { firstName = "User", lastName = "Number 9", email = "user09@example.org", phoneNumber = "555009", attributes = new { locale = "es" } });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(alias, (await saved.Json()).GetProperty("profile").GetProperty("directory").GetString());

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutJson($"/api/admin/users/{id}/password", new { password = TestData.Password })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostJson($"/api/admin/users/{id}/actions/send-password-reset", new { })).StatusCode);
        var token = await AccountTestData.TokenAsync(fixture, id, (users, user) => users.GeneratePasswordResetTokenAsync(user));
        using var anonymous = fixture.CreateBrowser();
        await AccountTestData.PostPageFormAsync(anonymous, "/forgot-password", "/reset-password", new() { ["userId"] = id, ["token"] = token, ["password"] = TestData.Password });
        Assert.Null((await AccountTestData.FindUserAsync(fixture, id)).PasswordHash);
    }

    [Fact]
    public async Task A_directory_that_does_not_answer_is_said_and_does_not_stop_the_local_users()
    {
        // On its own database: while it is there, nobody else could sign in for the first time.
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("IdP:Storage:Provider", "InMemory"));
        var db = factory.Services.GetRequiredService<IIdPDatabase>();
        await db.Directories.InsertAsync(new DirectoryDocument { Alias = "dead", DisplayName = "Dead", Host = "127.0.0.1", Port = 1, Security = LdapSecurity.None, BaseDn = "dc=x" }, Ct);
        using var browser = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Contains("cannot be checked", await SignInAsync(browser, "user16"), StringComparison.Ordinal);
        Assert.Null(await DirectoryTestData.SignInAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword));
    }

    private static Task<string?> SignInAsync(IdPFixture fixture, string uid) => DirectoryTestData.SignInAsync(fixture, uid, DirectoryTestData.Password(uid));

    private static Task<string?> SignInAsync(HttpClient browser, string uid) => DirectoryTestData.SignInAsync(browser, uid, DirectoryTestData.Password(uid));

    private async Task<IdPUser> FindAsync(string uid) => (await fixture.Db.Users.FindAsync(u => u.UserName == uid, Ct))!;

    private static async Task<string> CreateGroupAsync(HttpClient admin)
    {
        var response = await admin.PostJson("/api/admin/groups", new { name = TestData.NewName("group") });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Json()).GetProperty("id").GetString()!;
    }
}
