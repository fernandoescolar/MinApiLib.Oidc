// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Ldap;

/// <summary>The LDAP server of the IdP, with the tools of OpenLDAP, as the applications that only speak LDAP use it.</summary>
public sealed class LdapServerTests(InstallationsFixture installations)
{
    private const string Base = IdPInstallation.LdapBaseDn;

    [Theory, EveryDatabase]
    public async Task An_application_reads_the_users_and_groups_over_TLS(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync(new { firstName = "Ana", lastName = "Ruiz" });
        var disabled = await admin.CreateUserAsync();
        await admin.PutAsync("users/" + disabled.Id, new { enabled = false });
        var group = AdminApi.NewName("group");
        await admin.PostAsync($"groups/{await admin.CreateGroupAsync(group)}/members", new { userId = user.Id });
        var (dn, password, _) = await CreateAccountAsync(admin);

        foreach (var (uri, options) in new[] { (Ldaps(idp), Array.Empty<string>()), (Ldap(idp), ["-ZZ"]), (Ldaps(idp), ["-E", "pr=1/noprompt"]) })
        {
            var search = await RunAsync(idp, "ldapsearch", uri, dn, password, [.. options, "-LLL", "-b", Base, $"(|(uid={user.UserName})(uid={disabled.UserName})(cn={group}))", "*", "memberOf"]);

            Assert.True(search.ExitCode == 0, search.Stderr);
            var lines = search.Stdout.Split('\n', StringSplitOptions.TrimEntries);
            Assert.Contains($"dn: uid={user.UserName},ou=users,{Base}", lines);
            Assert.Contains("cn: Ana Ruiz", lines);
            Assert.Contains($"memberOf: cn={group},ou=groups,{Base}", lines);
            Assert.Contains($"member: uid={user.UserName},ou=users,{Base}", lines);
            Assert.DoesNotContain(disabled.UserName, search.Stdout, StringComparison.Ordinal);
        }
    }

    [Theory, EveryDatabase]
    public async Task It_refuses_passwords_in_clear_strangers_and_changes(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var (dn, password, name) = await CreateAccountAsync(admin);

        Assert.Equal(13, (await RunAsync(idp, "ldapwhoami", Ldap(idp), dn, password)).ExitCode);
        Assert.Equal(49, (await RunAsync(idp, "ldapwhoami", Ldaps(idp), dn, "wrong")).ExitCode);
        Assert.Equal(53, (await RunAsync(idp, "ldapdelete", Ldaps(idp), dn, password, "uid=admin,ou=users," + Base)).ExitCode);
        Assert.Equal(0, (await RunAsync(idp, "ldapwhoami", Ldaps(idp), dn, password)).ExitCode);

        await admin.DeleteAsync("ldap/accounts/" + name);

        Assert.Equal(49, (await RunAsync(idp, "ldapwhoami", Ldaps(idp), dn, password)).ExitCode);
    }

    [Theory, EveryDatabase]
    public async Task A_user_binds_with_its_password_and_only_reads_its_entry(Database database)
    {
        var idp = await installations.GetAsync(database);
        var user = await (await idp.AdminAsync()).CreateUserAsync();
        var dn = $"uid={user.UserName},ou=users,{Base}";

        var search = await RunAsync(idp, "ldapsearch", Ldaps(idp), dn, user.Password, "-LLL", "-b", Base, "(objectClass=person)", "uid");

        Assert.True(search.ExitCode == 0, search.Stderr);
        Assert.Equal(["uid: " + user.UserName], search.Stdout.Split('\n', StringSplitOptions.TrimEntries).Where(l => l.StartsWith("uid: ", StringComparison.Ordinal)));
        Assert.Equal(49, (await RunAsync(idp, "ldapwhoami", Ldaps(idp), dn, "wrong")).ExitCode);
    }

    private static string Ldap(IdPInstallation idp) => $"ldap://{idp.Name}";

    private static string Ldaps(IdPInstallation idp) => $"ldaps://{idp.Name}";

    private static async Task<(string Dn, string Password, string Name)> CreateAccountAsync(AdminApi admin)
    {
        var name = AdminApi.NewName("app");
        var created = await admin.PostAsync("ldap/accounts", new { name });
        return (created.Body.GetProperty("account").GetProperty("dn").GetString()!, created.Value("password")!, name);
    }

    private Task<ExecResult> RunAsync(IdPInstallation idp, string tool, string uri, string dn, string password, params string[] arguments)
        => installations.Directory.ExecAsync(["env", "LDAPTLS_CACERT=" + idp.LdapCertificatePath, "LDAPTLS_REQCERT=demand", tool, "-x", "-o", "nettimeout=10", "-o", "ldif-wrap=no", "-H", uri, "-D", dn, "-w", password, .. arguments]);
}
