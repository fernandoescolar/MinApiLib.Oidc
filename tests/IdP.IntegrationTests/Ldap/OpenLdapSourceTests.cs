// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Ldap;

/// <summary>The users of an OpenLDAP server sign in with the password they have there.</summary>
public sealed class OpenLdapSourceTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase("ldaps", "startTls")]
    public async Task A_user_of_the_directory_signs_in_to_an_application(Database database, string security)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await AddPersonAsync();
        var role = AdminApi.NewName("role");
        await admin.PostAsync("roles", new { name = role });
        var group = AdminApi.NewName("group");
        var groupId = await admin.CreateGroupAsync(group, role);
        var groupDn = $"cn={group},ou=groups,{OpenLdapFixture.BaseDn}";
        await installations.Directory.ModifyAsync($"dn: {groupDn}\nchangetype: add\nobjectClass: groupOfUniqueNames\ncn: {group}\nuniqueMember: {OpenLdapFixture.UserDn(user.UserName)}\n");
        await AddDirectoryAsync(admin, user, security, new { groups = new[] { new { dn = groupDn, groupId } }, attributes = new { job = "title" } });
        var client = await admin.CreateClientAsync(["authorization_code"], new { alwaysIncludeUserClaimsInIdToken = true });

        var tokens = await client.SignInAsync(user, "openid profile email phone roles");

        var claims = await idp.ValidateAsync(tokens.IdToken, client.Id, "JWT");
        Assert.Equal(user.UserName, claims.GetClaim("preferred_username").Value);
        Assert.Equal("Ana Ruiz", claims.GetClaim("name").Value);
        Assert.Equal(user.UserName + "@example.org", claims.GetClaim("email").Value);
        Assert.Equal("true", claims.GetClaim("email_verified").Value);
        Assert.Equal("+34600000000", claims.GetClaim("phone_number").Value);
        Assert.Equal(role, claims.GetClaim("role").Value);
        Assert.Equal(group, claims.GetClaim("groups").Value);
        var copied = (await admin.GetAsync("users/" + claims.Subject)).Text;
        Assert.Contains("Tester", copied, StringComparison.Ordinal);
    }

    [Theory, EveryDatabase]
    public async Task The_password_is_the_one_of_the_directory(Database database)
    {
        var idp = await installations.GetAsync(database);
        var user = await AddPersonAsync();
        await AddDirectoryAsync(await idp.AdminAsync(), user, "ldaps");
        (await SignInAsync(idp, user with { Password = "wrong" })).Is("login");
        (await SignInAsync(idp, user)).Is("account");

        await installations.Directory.ModifyAsync($"dn: {OpenLdapFixture.UserDn(user.UserName)}\nchangetype: modify\nreplace: userPassword\nuserPassword: Changed-123456\n");

        (await SignInAsync(idp, user)).Is("login");
        (await SignInAsync(idp, user with { Password = "Changed-123456" })).Is("account");
    }

    [Theory, EveryDatabase]
    public async Task Who_leaves_the_directory_loses_the_access(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        // Two users: a synchronization that finds nobody disables nobody.
        var stays = await AddPersonAsync();
        var leaves = await AddPersonAsync();
        var alias = await AddDirectoryAsync(admin, stays, "ldaps", new { userFilter = $"(|(uid={stays.UserName})(uid={leaves.UserName}))" });
        var client = await admin.CreateClientAsync(["authorization_code"], new { allowOfflineAccess = true });
        var kept = await client.SignInAsync(stays, "openid offline_access");
        var lost = await client.SignInAsync(leaves, "openid offline_access");

        await installations.Directory.ModifyAsync($"dn: {OpenLdapFixture.UserDn(leaves.UserName)}\nchangetype: delete\n");
        await admin.PostAsync($"directories/{alias}/actions/sync", new { });

        (await client.TokenAsync("refresh_token", ("refresh_token", lost.RefreshToken!))).Failed("invalid_grant");
        (await SignInAsync(idp, leaves)).Is("login");
        (await client.TokenAsync("refresh_token", ("refresh_token", kept.RefreshToken!))).Succeeded();
    }

    private static async Task<BrowserPage> SignInAsync(IdPInstallation idp, TestUser user)
    {
        using var browser = idp.OpenBrowser();
        return await browser.SignInAsync(user);
    }

    private async Task<TestUser> AddPersonAsync()
    {
        var uid = AdminApi.NewName("ana");
        var dn = OpenLdapFixture.UserDn(uid);
        await installations.Directory.ModifyAsync($"dn: {dn}\nchangetype: add\nobjectClass: inetOrgPerson\nuid: {uid}\ncn: Ana Ruiz\ngivenName: Ana\nsn: Ruiz\nmail: {uid}@example.org\ntelephoneNumber: +34600000000\ntitle: Tester\nuserPassword: Secret-{uid}\n");
        return new(dn, uid, "Secret-" + uid);
    }

    /// <summary>Adds the OpenLDAP server as a directory with only that user; answers its alias.</summary>
    private async Task<string> AddDirectoryAsync(AdminApi admin, TestUser user, string security, object? settings = null)
    {
        var alias = AdminApi.NewName("dir");
        var body = new JsonObject
        {
            ["alias"] = alias,
            ["displayName"] = "Corporate",
            ["host"] = OpenLdapFixture.NetworkAlias,
            ["security"] = security,
            ["trustedCertificates"] = installations.Directory.Certificate.ExportCertificatePem(),
            ["bindDn"] = OpenLdapFixture.AdminDn,
            ["bindPassword"] = OpenLdapFixture.AdminPassword,
            ["baseDn"] = OpenLdapFixture.BaseDn,
            ["userFilter"] = $"(uid={user.UserName})"
        };
        foreach (var (name, value) in JsonSerializer.SerializeToNode(settings ?? new { })!.AsObject())
        {
            body[name] = value?.DeepClone();
        }

        await admin.PostAsync("directories", body);
        return alias;
    }
}
