// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.LdapAccounts;

internal static class LdapTestData
{
    public const string BaseDn = "dc=idp,dc=test";
    public const string Password = "Secret-123456";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A self-signed certificate with its key, as PEM.</summary>
    public static string CreateCertificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        request.CertificateExtensions.Add(names.Build());
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        return certificate.ExportCertificatePem() + "\n" + key.ExportPkcs8PrivateKeyPem();
    }

    public static async Task<(string Name, string Dn, string Password)> CreateAccountAsync(HttpClient admin)
    {
        var name = TestData.NewName("app").ToLowerInvariant();
        var response = await admin.PostJson("/api/admin/ldap/accounts", new { name });
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Text());
        var body = await response.Json();
        return (name, body.GetProperty("account").GetProperty("dn").GetString()!, body.GetProperty("password").GetString()!);
    }

    public static Task<LdapClient> ConnectAsync(IdPFixture fixture)
        => LdapClient.ConnectAsync(new()
        {
            Host = "localhost",
            Port = fixture.Factory.Services.GetRequiredService<LdapServer>().TlsPort!.Value,
            TrustedCertificates = [X509CertificateLoader.LoadCertificateFromFile(fixture.LdapCertificatePath)]
        }, Ct);

    public static async Task<LdapClient> BindAsync(IdPFixture fixture, string dn, string password)
    {
        var client = await ConnectAsync(fixture);
        await client.BindAsync(dn, password, Ct);
        return client;
    }

    /// <summary>A client of an application.</summary>
    public static async Task<LdapClient> BindAsync(IdPFixture fixture)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var account = await CreateAccountAsync(admin);
        return await BindAsync(fixture, account.Dn, account.Password);
    }

    /// <summary>The result of a bind, as a code.</summary>
    public static async Task<LdapResultCode> TryBindAsync(IdPFixture fixture, string dn, string password)
    {
        await using var client = await ConnectAsync(fixture);
        try
        {
            await client.BindAsync(dn, password, Ct);
            return LdapResultCode.Success;
        }
        catch (LdapException ex)
        {
            return ex.ResultCode;
        }
    }

    public static async Task<List<LdapEntry>> ListAsync(LdapClient client, string filter, string baseDn = BaseDn, params string[] attributes)
    {
        var entries = new List<LdapEntry>();
        await foreach (var entry in client.SearchAsync(new LdapSearch(baseDn, LdapFilter.Parse(filter)) { PageSize = 100, Attributes = attributes }, Ct))
        {
            entries.Add(entry);
        }

        return entries;
    }

    /// <summary>Creates a user with <see cref="Password"/>; its name is unique and in lower case.</summary>
    public static async Task<IdPUser> CreateUserAsync(IdPFixture fixture, Action<IdPUser>? change = null)
    {
        var name = TestData.NewName("ldap").ToLowerInvariant();
        var user = new IdPUser { UserName = name, FirstName = "Ana", LastName = "Ruiz", Email = name + "@example.com", EmailConfirmed = true };
        change?.Invoke(user);
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<UserManager<IdPUser>>().CreateAsync(user, Password);
        Assert.True(result.Succeeded, string.Join(' ', result.Errors.Select(e => e.Description)));
        return user;
    }

    public static async Task<IdPGroup> CreateGroupAsync(IdPFixture fixture, string? description = null)
    {
        var group = new IdPGroup { Name = TestData.NewName("Group, with comma "), Description = description };
        await fixture.Db.Groups.InsertAsync(group, Ct);
        return group;
    }

    public static string UserDn(IdPUser user) => $"uid={user.UserName},ou=users,{BaseDn}";

    public static string GroupDn(IdPGroup group) => $"cn={DistinguishedName.Escape(group.Name)},ou=groups,{BaseDn}";
}
