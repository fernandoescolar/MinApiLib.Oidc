// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>With a certificate, a copy of the database does not have the keys that open what is in it.</summary>
public sealed class DataProtectionCertificateTests(IdPFixture fixture) : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("idp-keys-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string CreateCertificate(string name)
    {
        using var key = System.Security.Cryptography.RSA.Create(2048);
        var request = new System.Security.Cryptography.X509Certificates.CertificateRequest("CN=" + name, key, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        var path = Path.Combine(_folder, name + ".pem");
        File.WriteAllText(path, certificate.ExportCertificatePem() + "\n" + key.ExportPkcs8PrivateKeyPem());
        return path;
    }

    private WebApplicationFactory<Program> Start(params (string Key, string Value)[] settings)
        => fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("IdP:Storage:Provider", "Sqlite").UseSetting("ConnectionStrings:Sqlite", "Data Source=" + Path.Combine(_folder, "idp.db") + ";Pooling=False");
            foreach (var (key, value) in settings)
            {
                builder.UseSetting("IdP:DataProtection:" + key, value);
            }
        });

    private static List<string> Keys(WebApplicationFactory<Program> factory)
        => factory.Services.GetRequiredService<Microsoft.AspNetCore.DataProtection.Repositories.IXmlRepository>().GetAllElements().Select(e => e.ToString()).ToList();

    private static Microsoft.AspNetCore.DataProtection.IDataProtector Protector(WebApplicationFactory<Program> factory)
        => Microsoft.AspNetCore.DataProtection.DataProtectionCommonExtensions.CreateProtector(
            factory.Services.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(), "test");

    [Fact]
    public async Task The_keys_in_the_database_are_encrypted()
    {
        await using var factory = Start(("Certificate:Path", CreateCertificate("one")));
        using var browser = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/login", TestContext.Current.CancellationToken)).StatusCode);

        var keys = Keys(factory);

        Assert.NotEmpty(keys);
        Assert.All(keys, key =>
        {
            Assert.Contains("EncryptedData", key, StringComparison.Ordinal);
            Assert.DoesNotContain("<masterKey", key, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task A_new_certificate_reads_the_keys_of_the_one_before()
    {
        var (first, second) = (CreateCertificate("first"), CreateCertificate("second"));
        byte[] secret;
        await using (var before = Start(("Certificate:Path", first)))
        {
            secret = Protector(before).Protect([1, 2, 3]);
        }

        await using var after = Start(("Certificate:Path", second), ("PreviousCertificates:0:Path", first));
        await using var without = Start(("Certificate:Path", second));

        Assert.Equal([1, 2, 3], Protector(after).Unprotect(secret));
        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(() => Protector(without).Unprotect(secret));
    }
}
