// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Testing;

/// <summary>
/// An OpenLDAP server in Docker: <c>dc=example,dc=org</c> with users in <c>ou=people</c> (password <c>Secret-&lt;uid&gt;</c>)
/// and groups in <c>ou=groups</c>, in clear, with StartTLS and with LDAPS.
/// </summary>
public sealed class OpenLdapFixture : IAsyncLifetime
{
    public const string BaseDn = "dc=example,dc=org";
    public const string AdminDn = "cn=admin," + BaseDn;
    public const string AdminPassword = "admin-password";
    public const int Users = 25;

    private readonly RSA _key = RSA.Create(2048);
    private IContainer? _container;

    /// <summary>The network where other containers find the server as <see cref="NetworkAlias"/>, if any.</summary>
    public INetwork? Network { get; init; }

    public const string NetworkAlias = "openldap";

    /// <summary>The certificate of the server, which signs itself.</summary>
    public X509Certificate2 Certificate { get; private set; } = default!;

    public string Host => "localhost";

    public int Port => _container!.GetMappedPublicPort(389);

    public int TlsPort => _container!.GetMappedPublicPort(636);

    public static string UserDn(string uid) => $"uid={uid},ou=people,{BaseDn}";

    public async ValueTask InitializeAsync()
    {
        var request = new CertificateRequest("CN=localhost", _key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddDnsName(NetworkAlias);
        request.CertificateExtensions.Add(names.Build());
        Certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));

        const string Certificates = "/container/service/slapd/assets/certs/";
        var builder = new ContainerBuilder("osixia/openldap:1.5.0")
            .WithEnvironment(new Dictionary<string, string>
            {
                ["LDAP_ORGANISATION"] = "Example",
                ["LDAP_DOMAIN"] = "example.org",
                ["LDAP_ADMIN_PASSWORD"] = AdminPassword,
                ["LDAP_TLS_VERIFY_CLIENT"] = "never",
                ["LDAP_TLS_CRT_FILENAME"] = "server.crt",
                ["LDAP_TLS_KEY_FILENAME"] = "server.key",
                ["LDAP_TLS_CA_CRT_FILENAME"] = "server.crt"
            })
            .WithPortBinding(389, true)
            .WithPortBinding(636, true)
            .WithResourceMapping(Encoding.ASCII.GetBytes(Certificate.ExportCertificatePem()), Certificates + "server.crt")
            .WithResourceMapping(Encoding.ASCII.GetBytes(_key.ExportPkcs8PrivateKeyPem()), Certificates + "server.key")
            .WithResourceMapping(Encoding.UTF8.GetBytes(Ldif()), "/tmp/data.ldif")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("ldapsearch", "-x", "-H", "ldaps://localhost", "-b", string.Empty, "-s", "base"));
        _container = (Network == null ? builder : builder.WithNetwork(Network).WithNetworkAliases(NetworkAlias)).Build();
        await _container.StartAsync();
        await RunAsync("ldapadd", "-f", "/tmp/data.ldif");
    }

    /// <summary>Changes the directory with LDIF, as its administrator would.</summary>
    public async Task ModifyAsync(string ldif)
    {
        var file = $"/tmp/{Guid.NewGuid():N}.ldif";
        await _container!.CopyAsync(Encoding.UTF8.GetBytes(ldif.ReplaceLineEndings("\n")), file);
        await RunAsync("ldapmodify", "-f", file);
    }

    /// <summary>Puts a file in the container, for its tools.</summary>
    public Task CopyAsync(string content, string path) => _container!.CopyAsync(Encoding.UTF8.GetBytes(content), path);

    /// <summary>Runs one of the tools of OpenLDAP in the container.</summary>
    public Task<ExecResult> ExecAsync(params string[] command) => _container!.ExecAsync(command, TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
        }

        Certificate?.Dispose();
        _key.Dispose();
    }

    private async Task RunAsync(string command, params string[] arguments)
    {
        // TLS without checking the certificate: it is the server itself.
        var result = await _container!.ExecAsync(["env", "LDAPTLS_REQCERT=never", command, "-x", "-H", "ldap://localhost", "-D", AdminDn, "-w", AdminPassword, .. arguments]);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"{command} failed: {result.Stderr}");
        }
    }

    private static string Ldif()
    {
        var ldif = new StringBuilder();
        foreach (var unit in new[] { "people", "groups" })
        {
            ldif.Append($"dn: ou={unit},{BaseDn}\nobjectClass: organizationalUnit\nou: {unit}\n\n");
        }

        for (var i = 1; i <= Users; i++)
        {
            var uid = $"user{i:00}";
            ldif.Append($"dn: {UserDn(uid)}\nobjectClass: inetOrgPerson\nuid: {uid}\ncn: User {i}\ngivenName: User\nsn: Number {i}\nmail: {uid}@example.org\ntelephoneNumber: 555{i:000}\ntitle: Tester\nuserPassword: Secret-{uid}\n\n");
        }

        ldif.Append($"dn: {UserDn("alvaro")}\nobjectClass: inetOrgPerson\nuid: alvaro\ncn:: {Convert.ToBase64String(Encoding.UTF8.GetBytes("Álvaro (Ñ) *"))}\nsn:: {Convert.ToBase64String(Encoding.UTF8.GetBytes("Núñez"))}\nuserPassword: Secret-alvaro\n\n");
        ldif.Append($"dn: cn=admins,ou=groups,{BaseDn}\nobjectClass: groupOfUniqueNames\ncn: admins\nuniqueMember: {UserDn("user01")}\nuniqueMember: {UserDn("user02")}\n\n");
        ldif.Append($"dn: cn=staff,ou=groups,{BaseDn}\nobjectClass: groupOfUniqueNames\ncn: staff\nuniqueMember: {UserDn("user01")}\nuniqueMember: {UserDn("user03")}\n");
        return ldif.ToString();
    }
}
