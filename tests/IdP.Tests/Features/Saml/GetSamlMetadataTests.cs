// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class GetSamlMetadataTests(IdPFixture fixture)
{
    [Fact]
    public async Task Says_the_addresses_and_the_certificate_of_the_server()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/saml/metadata");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/samlmetadata+xml", response.Content.Headers.ContentType!.MediaType);
        var metadata = SamlApp.Parse(await response.Text());
        Assert.Equal(SamlApp.IdP, metadata.GetAttribute("entityID"));
        Assert.Equal(SamlApp.SignInUrl, SamlApp.Find(metadata, "SingleSignOnService")!.GetAttribute("Location"));
        Assert.Equal(SamlApp.LogoutEndpoint, SamlApp.Find(metadata, "SingleLogoutService")!.GetAttribute("Location"));
        Assert.NotEmpty(await SamlApp.CertificatesAsync(browser));
    }
}
