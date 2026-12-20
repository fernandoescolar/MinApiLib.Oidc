// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class ReadSamlMetadataTests(IdPFixture fixture)
{
    private const string Path = "/api/admin/saml/read-metadata";

    [Fact]
    public async Task Returns_200_with_the_settings_and_saves_nothing()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var certificate = Convert.ToBase64String(Saml.SamlApp.Certificate.RawData);
        var entityId = "https://" + TestData.NewName("sp") + ".example.com";
        var xml = $"""
            <EntityDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata" entityID="{entityId}">
              <SPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol" AuthnRequestsSigned="true">
                <KeyDescriptor><KeyInfo xmlns="http://www.w3.org/2000/09/xmldsig#"><X509Data><X509Certificate>{certificate}</X509Certificate></X509Data></KeyInfo></KeyDescriptor>
                <SingleLogoutService Binding="urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST" Location="{entityId}/logout"/>
                <NameIDFormat>urn:oasis:names:tc:SAML:1.1:nameid-format:emailAddress</NameIDFormat>
                <AssertionConsumerService Binding="urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST" Location="{entityId}/one" index="1"/>
                <AssertionConsumerService Binding="urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST" Location="{entityId}/two" index="2" isDefault="true"/>
              </SPSSODescriptor>
            </EntityDescriptor>
            """;

        var response = await admin.PostJson(Path, new { xml });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saml = JsonNode.Parse(await response.Text())!;
        Assert.Equal(entityId, (string?)saml["entityId"]);
        Assert.Equal([entityId + "/two", entityId + "/one"], saml["consumerServices"]!.AsArray().Select(s => (string?)s!["url"]));
        Assert.Equal("post", (string?)saml["logoutBinding"]);
        Assert.Equal("email", (string?)saml["userId"]);
        Assert.True((bool)saml["requireSignedRequests"]!);
        Assert.Equal(certificate, (string?)saml["encryptionCertificate"]);
        Assert.False(await fixture.Db.SamlApplications.AnyAsync(a => a.EntityId == entityId, TestContext.Current.CancellationToken));

        // What it answers is what a client takes.
        var clientId = TestData.NewName("saml");
        var created = await admin.PostJson("/api/admin/clients", new JsonObject { ["clientId"] = clientId, ["protocolType"] = "saml2p", ["saml"] = saml.DeepClone() });
        Assert.True(created.StatusCode == HttpStatusCode.Created, await created.Text());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not xml")]
    [InlineData("<!DOCTYPE x [<!ENTITY e SYSTEM \"file:///etc/passwd\">]><EntityDescriptor xmlns=\"urn:oasis:names:tc:SAML:2.0:metadata\" entityID=\"&e;\"/>")]
    [InlineData("<EntityDescriptor xmlns=\"urn:oasis:names:tc:SAML:2.0:metadata\" entityID=\"x\"/>")]
    public async Task Returns_400_when_it_is_not_the_metadata_of_an_application(string xml)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson(Path, new { xml });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("root:", await response.Text(), StringComparison.Ordinal);
    }
}
