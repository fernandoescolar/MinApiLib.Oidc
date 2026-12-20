// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SamlCertificates;

public sealed class GetSamlServerTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_addresses_and_the_certificate_without_its_key()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get("/api/admin/saml");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var server = await response.Json();
        Assert.Equal("http://localhost/saml/metadata", server.GetProperty("entityId").GetString());
        Assert.Equal("http://localhost/saml/start", server.GetProperty("startUrl").GetString());
        var active = server.GetProperty("certificates")[0];
        Assert.True(active.GetProperty("active").GetBoolean());
        Assert.False(active.GetProperty("endsSoon").GetBoolean());
        Assert.StartsWith("-----BEGIN CERTIFICATE-----", active.GetProperty("pem").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain("PRIVATE KEY", await response.Text(), StringComparison.Ordinal);
        Assert.DoesNotContain("pfx", await response.Text(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Warns_when_the_certificate_ends_soon_and_so_does_the_dashboard_if_somebody_uses_it()
    {
        await using var host = new Keys.KeysHost(fixture, ("IdP:Saml:CertificateLifetimeDays", "90"));
        using var admin = await host.AdminAsync();
        Assert.False((await SamlCertificatesTestData.ListAsync(admin))[0].GetProperty("endsSoon").GetBoolean());

        await using var ending = new Keys.KeysHost(fixture, ("IdP:Saml:CertificateLifetimeDays", "30"));
        using var other = await ending.AdminAsync();
        Assert.True((await SamlCertificatesTestData.ListAsync(other))[0].GetProperty("endsSoon").GetBoolean());
        Assert.Equal(JsonValueKind.Null, (await other.GetJson("/api/admin/dashboard")).GetProperty("samlCertificateEnds").ValueKind);
        await Saml.SamlApp.CreateAsync(other);
        Assert.Equal(JsonValueKind.String, (await other.GetJson("/api/admin/dashboard")).GetProperty("samlCertificateEnds").ValueKind);
    }
}
