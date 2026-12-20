// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SamlCertificates;

public sealed class ActivateSamlCertificateTests(IdPFixture fixture)
{
    [Fact]
    public async Task Signs_with_the_new_certificate_and_can_go_back()
    {
        await using var host = new Keys.KeysHost(fixture);
        using var admin = await host.AdminAsync();
        var app = await Saml.SamlApp.CreateAsync(admin);
        var old = (await SamlCertificatesTestData.ListAsync(admin))[0].Id();
        var id = await SamlCertificatesTestData.CreateAsync(admin);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostRawJson($"{SamlCertificatesTestData.Path}/{id}/activate", "{}")).StatusCode);

        var certificates = await SamlCertificatesTestData.ListAsync(admin);
        Assert.Equal([id, old], certificates.Select(c => c.Id()));
        Assert.Equal([true, false], certificates.Select(c => c.GetProperty("active").GetBoolean()));
        var (_, xml, _) = await Saml.SamlApp.PostedAsync(await app.SignInAsync(admin));
        using var signer = X509Certificate2.CreateFromPem(certificates[0].GetProperty("pem").GetString()!);
        Assert.True(SamlSignature.IsValid(Saml.SamlApp.Find(xml, "Assertion")!, [signer]));

        host.Clock.Ahead += TimeSpan.FromSeconds(1);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostRawJson($"{SamlCertificatesTestData.Path}/{old}/activate", "{}")).StatusCode);
        Assert.Equal(old, (await SamlCertificatesTestData.ListAsync(admin))[0].Id());
    }

    [Fact]
    public async Task Returns_404_when_the_certificate_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostRawJson(SamlCertificatesTestData.Path + "/missing/activate", "{}")).StatusCode);
    }
}
