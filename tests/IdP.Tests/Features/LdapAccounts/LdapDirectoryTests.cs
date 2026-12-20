// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.LdapAccounts;

/// <summary>What the applications see in the LDAP server.</summary>
public sealed class LdapDirectoryTests(IdPFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_user_has_its_attributes_and_groups()
    {
        var group = await LdapTestData.CreateGroupAsync(fixture);
        var user = await LdapTestData.CreateUserAsync(fixture, u =>
        {
            u.PhoneNumber = "+34 600 000 000";
            u.Attributes["department"] = "Sales";
            u.Attributes["picture"] = "https://example.com/a.png";
            u.Groups = [group.Id, "deleted"];
        });
        await using var client = await LdapTestData.BindAsync(fixture);

        var entry = Assert.Single(await LdapTestData.ListAsync(client, $"(&(objectClass=person)(|(uid={user.UserName.ToUpperInvariant()})(mail={user.UserName})))", attributes: ["*", "+"]));

        Assert.Equal(LdapTestData.UserDn(user), entry.Dn);
        Assert.Equal(("Ana Ruiz", "Ruiz", "Ana", "Sales", "+34 600 000 000"), (entry.Text("cn"), entry.Text("sn"), entry.Text("givenName"), entry.Text("departmentNumber"), entry.Text("telephoneNumber")));
        Assert.Equal(user.Email, entry.Text("mail"));
        Assert.Equal([LdapTestData.GroupDn(group)], entry.Texts("memberOf"));
        Assert.Equal(Guid.Parse(user.Id).ToString(), entry.Text("entryUUID"));
        Assert.DoesNotContain(entry.Attributes, a => a.Values.Any(v => Encoding.UTF8.GetString(v.Span).Contains("a.png", StringComparison.Ordinal) || Encoding.UTF8.GetString(v.Span) == user.PasswordHash));
    }

    [Fact]
    public async Task A_user_is_found_by_each_attribute()
    {
        var group = await LdapTestData.CreateGroupAsync(fixture);
        var user = await LdapTestData.CreateUserAsync(fixture, u => u.Groups = [group.Id]);
        await using var client = await LdapTestData.BindAsync(fixture);
        var id = Guid.Parse(user.Id);

        foreach (var filter in new[]
        {
            $"(uid={user.UserName})", $"(mail={user.Email!.ToUpperInvariant()})", $"(entryUUID={id})", $"(uid={user.UserName[..^1]}*)", $"(&(cn=ana ruiz)(uid=*{user.UserName[5..]}))",
            $"(&(objectClass=inetOrgPerson)(memberOf={LdapFilter.Escape(LdapTestData.GroupDn(group))}))", $"(|(uid={user.UserName})(mail={user.Email})(memberOf={LdapFilter.Escape(LdapTestData.GroupDn(group))}))"
        })
        {
            Assert.Equal(user.UserName, Assert.Single(await LdapTestData.ListAsync(client, filter)).Text("uid"));
        }
    }

    [Fact]
    public async Task Disabled_users_and_addresses_that_are_not_verified_are_not_there()
    {
        var group = await LdapTestData.CreateGroupAsync(fixture);
        var disabled = await LdapTestData.CreateUserAsync(fixture, u => { u.Enabled = false; u.Groups = [group.Id]; });
        var unverified = await LdapTestData.CreateUserAsync(fixture, u => { u.EmailConfirmed = false; u.Groups = [group.Id]; });
        await using var client = await LdapTestData.BindAsync(fixture);

        Assert.Empty(await LdapTestData.ListAsync(client, $"(uid={disabled.UserName})"));
        Assert.Empty(await LdapTestData.ListAsync(client, $"(mail={unverified.Email})"));
        Assert.Null(Assert.Single(await LdapTestData.ListAsync(client, $"(uid={unverified.UserName})")).Text("mail"));
        Assert.Equal([LdapTestData.UserDn(unverified)], Assert.Single(await LdapTestData.ListAsync(client, $"(cn={LdapFilter.Escape(group.Name)})")).Texts("member"));
    }

    [Fact]
    public async Task Groups_are_found_by_name_and_member()
    {
        var group = await LdapTestData.CreateGroupAsync(fixture, "The description");
        var other = await LdapTestData.CreateGroupAsync(fixture);
        var user = await LdapTestData.CreateUserAsync(fixture, u => u.Groups = [group.Id]);
        await LdapTestData.CreateUserAsync(fixture, u => u.Groups = [other.Id]);
        await using var client = await LdapTestData.BindAsync(fixture);

        foreach (var filter in new[] { $"(&(objectClass=groupOfNames)(member={LdapTestData.UserDn(user)}))", $"(cn={LdapFilter.Escape(group.Name.ToUpperInvariant())})", $"(entryUUID={Guid.Parse(group.Id)})" })
        {
            var entry = Assert.Single(await LdapTestData.ListAsync(client, filter));
            Assert.Equal((LdapTestData.GroupDn(group), group.Name, "The description"), (entry.Dn, entry.Text("cn"), entry.Text("description")));
            Assert.Equal([LdapTestData.UserDn(user)], entry.Texts("member"));
        }
    }

    [Fact]
    public async Task Every_user_comes_once_in_pages()
    {
        var group = await LdapTestData.CreateGroupAsync(fixture);
        var names = new List<string>();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdPUser>>();
        for (var i = 0; i < 450; i++)
        {
            var name = TestData.NewName("page");
            names.Add(name);
            Assert.True((await users.CreateAsync(new IdPUser { UserName = name, Groups = [group.Id] })).Succeeded);
        }

        await using var client = await LdapTestData.BindAsync(fixture);

        var everyone = await LdapTestData.ListAsync(client, "(uid=page*)", attributes: ["uid"]);
        var members = await LdapTestData.ListAsync(client, $"(memberOf={LdapFilter.Escape(LdapTestData.GroupDn(group))})", attributes: ["uid"]);

        Assert.Equal(names.Order(StringComparer.Ordinal), everyone.Select(e => e.Text("uid")!).Order(StringComparer.Ordinal));
        Assert.Equal(names.Order(StringComparer.Ordinal), members.Select(e => e.Text("uid")!).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_user_binds_and_sees_only_itself()
    {
        var user = await LdapTestData.CreateUserAsync(fixture);
        await using var client = await LdapTestData.BindAsync(fixture, LdapTestData.UserDn(user), LdapTestData.Password);

        Assert.Equal(user.UserName, Assert.Single(await LdapTestData.ListAsync(client, "(objectClass=*)")).Text("uid"));
        Assert.Empty(await LdapTestData.ListAsync(client, "(uid=admin)"));
    }

    [Fact]
    public async Task Users_that_cannot_sign_in_alone_with_a_password_cannot_bind()
    {
        var mfa = await LdapTestData.CreateUserAsync(fixture, u => u.TwoFactorEnabled = true);
        var disabled = await LdapTestData.CreateUserAsync(fixture, u => u.Enabled = false);

        Assert.Equal(LdapResultCode.InvalidCredentials, await LdapTestData.TryBindAsync(fixture, LdapTestData.UserDn(mfa), LdapTestData.Password));
        Assert.Equal(LdapResultCode.InvalidCredentials, await LdapTestData.TryBindAsync(fixture, LdapTestData.UserDn(disabled), LdapTestData.Password));
        Assert.Equal(LdapResultCode.InvalidCredentials, await LdapTestData.TryBindAsync(fixture, $"uid=missing,ou=users,{LdapTestData.BaseDn}", LdapTestData.Password));
    }

    [Fact]
    public async Task Wrong_passwords_lock_the_user_on_the_login_page_too()
    {
        var user = await LdapTestData.CreateUserAsync(fixture);
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(LdapResultCode.InvalidCredentials, await LdapTestData.TryBindAsync(fixture, LdapTestData.UserDn(user), "wrong"));
        }

        Assert.Equal(LdapResultCode.InvalidCredentials, await LdapTestData.TryBindAsync(fixture, LdapTestData.UserDn(user), LdapTestData.Password));
        using var browser = fixture.CreateBrowser();
        var (_, model) = await Pages.ReadAsync(await Browser.SignInAsync(browser, user.UserName, LdapTestData.Password));
        Assert.Contains("locked", model.GetProperty("error").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_expired_account_cannot_bind()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (name, dn, password) = await LdapTestData.CreateAccountAsync(admin);
        var account = await fixture.Db.LdapAccounts.FindAsync(a => a.Name == name, Ct);
        account!.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await fixture.Db.LdapAccounts.ReplaceAsync(account, Ct);

        Assert.Equal(LdapResultCode.InvalidCredentials, await LdapTestData.TryBindAsync(fixture, dn, password));
    }

    [Fact]
    public async Task It_is_off_by_default_and_needs_a_certificate()
    {
        await using var off = fixture.Factory.WithWebHostBuilder(b => b.UseSetting("IdP:Storage:Provider", "InMemory").UseSetting("IdP:Ldap:Enabled", "false"));
        Assert.Null(off.Services.GetService<LdapServer>());
        Assert.False(new IdPOptions().Ldap.Enabled || new IdPOptions().Ldap.AllowUsers || new IdPOptions().Ldap.AllowPasswordsInClear);

        await using var insecure = fixture.Factory.WithWebHostBuilder(b => b.UseSetting("IdP:Storage:Provider", "InMemory").UseSetting("IdP:Ldap:Certificate:Path", ""));
        Assert.Contains("certificate", Assert.Throws<InvalidOperationException>(() => insecure.Services).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Users_cannot_bind_unless_it_is_allowed()
    {
        await using var host = fixture.Factory.WithWebHostBuilder(b => b.UseSetting("IdP:Storage:Provider", "InMemory").UseSetting("IdP:Ldap:AllowUsers", "false"));
        await using var scope = host.Services.CreateAsyncScope();
        var authenticator = scope.ServiceProvider.GetRequiredService<ILdapAuthenticator>();

        Assert.Null(await authenticator.AuthenticateAsync(new(DistinguishedName.Parse("uid=admin,ou=users," + LdapTestData.BaseDn), IdPFixture.AdminPassword, null), Ct));
    }
}
