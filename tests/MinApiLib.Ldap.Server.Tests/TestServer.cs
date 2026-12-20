// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

/// <summary>A server with users and groups in memory.</summary>
public sealed class TestServer : IAsyncDisposable
{
    public const string BaseDn = "dc=example,dc=com";
    public const string AppDn = "cn=app,ou=services," + BaseDn;
    public const string Password = "Secret-1";

    private static readonly Lazy<X509Certificate2> SharedCertificate = new(CreateCertificate);

    private readonly IHost _host;

    private TestServer(IHost host) => _host = host;

    public static X509Certificate2 Certificate => SharedCertificate.Value;

    public LdapServer Server => _host.Services.GetRequiredService<LdapServer>();

    public TestDirectory Directory => _host.Services.GetRequiredService<TestDirectory>();

    public static async Task<TestServer> StartAsync(Action<LdapServerOptions>? configure = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Services.AddSingleton<TestDirectory>();
        builder.Services.AddLdapServer(options =>
            {
                options.BaseDn = BaseDn;
                options.Port = 0;
                options.TlsPort = 0;
                options.Certificate = () => SslStreamCertificateContext.Create(Certificate, null, offline: true);
                configure?.Invoke(options);
            })
            .AddContainer<TestUsers>()
            .AddContainer<TestGroups>()
            .AddAuthenticator<TestAuthenticator>();
        var host = builder.Build();
        await host.StartAsync();
        return new TestServer(host);
    }

    public Task<LdapClient> ConnectAsync(LdapSecurity security = LdapSecurity.Ldaps)
        => LdapClient.ConnectAsync(new()
        {
            Host = "localhost",
            Port = (security == LdapSecurity.Ldaps ? Server.TlsPort : Server.Port)!.Value,
            Security = security,
            TrustedCertificates = [Certificate]
        }, TestContext.Current.CancellationToken);

    /// <summary>A client authenticated as an application, or as somebody else.</summary>
    public async Task<LdapClient> BindAsync(string dn = AppDn)
    {
        var client = await ConnectAsync();
        await client.BindAsync(dn, Password, TestContext.Current.CancellationToken);
        return client;
    }

    public static async Task<List<LdapEntry>> ListAsync(LdapClient client, string filter, string baseDn = BaseDn, LdapScope scope = LdapScope.WholeSubtree, int pageSize = 0, int sizeLimit = 0, params string[] attributes)
    {
        var entries = new List<LdapEntry>();
        var search = new LdapSearch(baseDn, LdapFilter.Parse(filter)) { Scope = scope, PageSize = pageSize, SizeLimit = sizeLimit, Attributes = attributes };
        await foreach (var entry in client.SearchAsync(search, TestContext.Current.CancellationToken))
        {
            entries.Add(entry);
        }

        return entries;
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
    }

    private static X509Certificate2 CreateCertificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddDnsName("host.testcontainers.internal");
        request.CertificateExtensions.Add(names.Build());
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
    }
}
