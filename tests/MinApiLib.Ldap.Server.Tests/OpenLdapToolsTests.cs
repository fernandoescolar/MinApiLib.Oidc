// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

/// <summary>The tools of OpenLDAP, which most programs use through its library, understand the server.</summary>
public class OpenLdapToolsTests
{
    [Fact]
    public async Task Search_with_every_security_and_pages_and_refuse_to_write()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var server = await TestServer.StartAsync(o => o.AllowPasswordsInClear = true);
        // Through a tunnel: the firewall of the host can refuse what comes from a container.
        await TestcontainersSettings.ExposeHostPortsAsync([(ushort)server.Server.Port!.Value, (ushort)server.Server.TlsPort!.Value], ct);
        await using var tools = new ContainerBuilder("osixia/openldap:1.5.0")
            .WithEntrypoint("sleep", "infinity")
            .WithResourceMapping(Encoding.ASCII.GetBytes(TestServer.Certificate.ExportCertificatePem()), "/tmp/ca.crt")
            .Build();
        await tools.StartAsync(ct);

        var clear = $"ldap://host.testcontainers.internal:{server.Server.Port}";
        var tls = $"ldaps://host.testcontainers.internal:{server.Server.TlsPort}";
        foreach (var (uri, options) in new[] { (clear, Array.Empty<string>()), (clear, ["-ZZ"]), (tls, ["-E", "pr=7/noprompt"]) })
        {
            var search = await RunAsync(tools, "ldapsearch", uri, [.. options, "-LLL", "-b", TestServer.BaseDn, "(&(objectClass=inetOrgPerson)(uid=user*))", "uid", "memberOf"]);
            Assert.True(search.ExitCode == 0, search.Stderr);
            Assert.Equal(25, search.Stdout.Split('\n').Count(line => line.StartsWith("uid: ", StringComparison.Ordinal)));
            Assert.Contains("memberOf: cn=admins,ou=groups," + TestServer.BaseDn, search.Stdout, StringComparison.Ordinal);
        }

        Assert.Contains("dn:" + TestServer.AppDn, (await RunAsync(tools, "ldapwhoami", tls)).Stdout, StringComparison.Ordinal);
        Assert.Equal(53, (await RunAsync(tools, "ldapdelete", tls, "uid=user01,ou=users," + TestServer.BaseDn)).ExitCode);
        Assert.Equal(49, (await RunAsync(tools, "ldapwhoami", tls, "-w", "wrong")).ExitCode);
    }

    private static Task<ExecResult> RunAsync(IContainer tools, string tool, string uri, params string[] arguments)
        => tools.ExecAsync(["env", "LDAPTLS_CACERT=/tmp/ca.crt", "LDAPTLS_REQCERT=demand", tool, "-x", "-o", "nettimeout=10", "-H", uri, "-D", TestServer.AppDn, "-w", TestServer.Password, .. arguments], TestContext.Current.CancellationToken);
}
