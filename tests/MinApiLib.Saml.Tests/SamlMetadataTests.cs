// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Tests;

public sealed class SamlMetadataTests
{
    private static string Application(string descriptor = "SPSSODescriptor", string entityId = TestData.App) =>
        $"""
        <md:EntityDescriptor xmlns:md="urn:oasis:names:tc:SAML:2.0:metadata" xmlns:ds="http://www.w3.org/2000/09/xmldsig#" entityID="{entityId}">
          <md:{descriptor} AuthnRequestsSigned="true" protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol">
            <md:KeyDescriptor use="signing"><ds:KeyInfo><ds:X509Data><ds:X509Certificate>
              {Convert.ToBase64String(TestData.AppCertificate.RawData, Base64FormattingOptions.InsertLineBreaks)}
            </ds:X509Certificate></ds:X509Data></ds:KeyInfo></md:KeyDescriptor>
            <md:KeyDescriptor><ds:KeyInfo><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(TestData.OtherCertificate.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo>
              <md:EncryptionMethod Algorithm="{SamlEncryption.Aes256Cbc}"/></md:KeyDescriptor>
            <md:SingleLogoutService Binding="{SamlConstants.Bindings.Redirect}" Location="https://app.example/slo" ResponseLocation="https://app.example/slo/done"/>
            <md:SingleLogoutService Binding="urn:oasis:names:tc:SAML:2.0:bindings:SOAP" Location="https://app.example/soap"/>
            <md:NameIDFormat>{SamlConstants.NameIdFormats.EmailAddress}</md:NameIDFormat>
            <md:AssertionConsumerService index="1" isDefault="true" Binding="{SamlConstants.Bindings.Post}" Location="{TestData.Acs}"/>
            <md:AssertionConsumerService index="2" Binding="urn:oasis:names:tc:SAML:2.0:bindings:HTTP-Artifact" Location="https://app.example/artifact"/>
          </md:{descriptor}>
        </md:EntityDescriptor>
        """;

    [Fact]
    public void It_reads_an_application()
    {
        var metadata = SamlServiceProviderMetadata.Read("\uFEFF\n" + Application());

        Assert.Equal(TestData.App, metadata.EntityId);
        Assert.Equal([new SamlEndpoint(TestData.Acs, SamlBinding.Post, 1, IsDefault: true)], metadata.AssertionConsumerServices);
        Assert.Equal([new SamlEndpoint("https://app.example/slo", SamlBinding.Redirect, ResponseUrl: "https://app.example/slo/done")], metadata.SingleLogoutServices);
        Assert.Equal([TestData.AppCertificate.Thumbprint, TestData.OtherCertificate.Thumbprint], metadata.SigningCertificates.Select(c => c.Thumbprint));
        Assert.Equal([TestData.OtherCertificate.Thumbprint], metadata.EncryptionCertificates.Select(c => c.Thumbprint));
        Assert.Equal([SamlEncryption.Aes256Cbc], metadata.EncryptionMethods);
        Assert.Equal([SamlConstants.NameIdFormats.EmailAddress], metadata.NameIdFormats);
        Assert.True(metadata.SignsRequests);
    }

    [Fact]
    public void It_finds_the_application_among_others()
    {
        static string Group(params string[] entities) => $"<md:EntitiesDescriptor xmlns:md=\"urn:oasis:names:tc:SAML:2.0:metadata\">{string.Concat(entities)}</md:EntitiesDescriptor>";

        Assert.Equal(TestData.App, SamlServiceProviderMetadata.Read(Group(Application("IDPSSODescriptor", "https://idp"), Application())).EntityId);
        Assert.Throws<SamlException>(() => SamlServiceProviderMetadata.Read(Group(Application(), Application(entityId: "https://two"))));
    }

    [Theory]
    [InlineData("not xml")]
    [InlineData("<html/>")]
    public void What_is_not_metadata_is_refused(string xml) => Assert.Throws<SamlException>(() => SamlServiceProviderMetadata.Read(xml));

    [Fact]
    public void The_metadata_of_an_identity_provider_is_not_of_an_application()
        => Assert.Throws<SamlException>(() => SamlServiceProviderMetadata.Read(Application("IDPSSODescriptor")));

    [Fact]
    public void A_certificate_that_is_not_one_is_refused()
    {
        var xml = Application().Replace(Convert.ToBase64String(TestData.OtherCertificate.RawData), "AAAA", StringComparison.Ordinal);
        Assert.Throws<SamlException>(() => SamlServiceProviderMetadata.Read(xml));
    }

    [Fact]
    public void It_writes_the_identity_provider()
    {
        var xml = TestData.Parse(new SamlIdentityProviderMetadata
        {
            EntityId = TestData.IdP,
            SingleSignOnUrl = "https://idp.example/saml/sso",
            SingleLogoutUrl = "https://idp.example/saml/logout",
            SigningCertificates = [TestData.IdPCertificate, TestData.OtherCertificate],
            NameIdFormats = [SamlConstants.NameIdFormats.Persistent]
        }.ToXml());

        const string md = SamlConstants.Namespaces.Metadata;
        Assert.Equal(TestData.IdP, xml.GetAttribute("entityID"));
        // In the order of the schema.
        Assert.Equal(["KeyDescriptor", "KeyDescriptor", "SingleLogoutService", "SingleLogoutService", "NameIDFormat", "SingleSignOnService", "SingleSignOnService"],
            TestData.Find(xml, "IDPSSODescriptor", md)!.ChildNodes.OfType<XmlElement>().Select(e => e.LocalName));
        Assert.Equal("https://idp.example/saml/sso", TestData.Find(xml, "SingleSignOnService", md)!.GetAttribute("Location"));
    }
}
