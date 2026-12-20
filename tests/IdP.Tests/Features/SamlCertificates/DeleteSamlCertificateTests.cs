// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SamlCertificates;

public sealed class DeleteSamlCertificateTests(IdPFixture fixture)
{
    [Fact]
    public async Task Deletes_a_certificate_that_does_not_sign()
    {
        await using var host = new Keys.KeysHost(fixture);
        using var admin = await host.AdminAsync();
        var active = (await SamlCertificatesTestData.ListAsync(admin))[0].Id();
        var id = await SamlCertificatesTestData.CreateAsync(admin);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.Delete($"{SamlCertificatesTestData.Path}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Delete($"{SamlCertificatesTestData.Path}/{active}")).StatusCode);

        Assert.Equal(active, Assert.Single(await SamlCertificatesTestData.ListAsync(admin)).Id());
        Assert.Single(await Saml.SamlApp.CertificatesAsync(admin));
    }

    [Fact]
    public async Task Returns_404_when_the_certificate_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Delete(SamlCertificatesTestData.Path + "/missing")).StatusCode);
    }
}
