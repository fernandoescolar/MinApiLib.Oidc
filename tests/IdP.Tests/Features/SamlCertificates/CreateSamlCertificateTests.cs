// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SamlCertificates;

public sealed class CreateSamlCertificateTests(IdPFixture fixture)
{
    [Fact]
    public async Task Publishes_the_next_certificate_without_signing_with_it()
    {
        await using var host = new Keys.KeysHost(fixture);
        using var admin = await host.AdminAsync();
        var before = Assert.Single(await SamlCertificatesTestData.ListAsync(admin));

        var id = await SamlCertificatesTestData.CreateAsync(admin);

        var after = await SamlCertificatesTestData.ListAsync(admin);
        Assert.Equal([before.Id(), id], after.Select(c => c.Id()));
        Assert.True(after[1].GetProperty("next").GetBoolean());
        Assert.Equal(2, (await Saml.SamlApp.CertificatesAsync(admin)).Count);
    }
}
