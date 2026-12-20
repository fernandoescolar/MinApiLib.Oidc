// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Tests;

public sealed class SamlResponseTests
{
    private static readonly X509Certificate2[] IdP = [TestData.IdPCertificate];

    private static XmlElement Reload(XmlElement element) => TestData.Parse(element.OuterXml);

    private static XmlElement Write(SamlResponse response, bool sign = false, X509Certificate2? encryption = null, SamlEncryptionAlgorithm algorithm = default)
        => Reload(response.ToXml(new() { SigningCertificate = TestData.IdPCertificate, SignResponse = sign, EncryptionCertificate = encryption, EncryptionAlgorithm = algorithm }));

    [Fact]
    public void The_assertion_says_who_for_whom_and_until_when()
    {
        var xml = Write(TestData.Response());

        Assert.Equal(TestData.Acs, xml.GetAttribute("Destination"));
        Assert.Equal("_request", xml.GetAttribute("InResponseTo"));
        Assert.Equal("ana@example.com", TestData.Find(xml, "NameID")!.InnerText);
        Assert.Equal(TestData.App, TestData.Find(xml, "Audience")!.InnerText);

        var confirmation = TestData.Find(xml, "SubjectConfirmationData")!;
        Assert.Equal(TestData.Acs, confirmation.GetAttribute("Recipient"));
        Assert.Equal("_request", confirmation.GetAttribute("InResponseTo"));
        Assert.Equal("2030-05-06T07:13:09Z", confirmation.GetAttribute("NotOnOrAfter"));

        var conditions = TestData.Find(xml, "Conditions")!;
        Assert.Equal("2030-05-06T07:07:09Z", conditions.GetAttribute("NotBefore"));
        Assert.Equal("2030-05-06T07:13:09Z", conditions.GetAttribute("NotOnOrAfter"));

        var statement = TestData.Find(xml, "AuthnStatement")!;
        Assert.Equal("_session", statement.GetAttribute("SessionIndex"));
        Assert.Equal("2030-05-06T07:05:09Z", statement.GetAttribute("AuthnInstant"));
        Assert.Equal(SamlConstants.AuthenticationContexts.PasswordProtectedTransport, TestData.Find(xml, "AuthnContextClassRef")!.InnerText);

        Assert.Equal(["ana@example.com", "a & b", "<c>"], xml.GetElementsByTagName("AttributeValue", SamlConstants.Namespaces.Assertion).OfType<XmlElement>().Select(v => v.InnerText));
    }

    [Fact]
    public void Without_a_request_it_refers_to_none()
    {
        var xml = Write(TestData.Response(inResponseTo: null));

        Assert.False(xml.HasAttribute("InResponseTo"));
        Assert.False(TestData.Find(xml, "SubjectConfirmationData")!.HasAttribute("InResponseTo"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_assertion_is_always_signed_and_the_response_when_it_is_asked(bool sign)
    {
        var xml = Write(TestData.Response(), sign);

        Assert.True(SamlSignature.IsValid(TestData.Find(xml, "Assertion")!, IdP));
        Assert.Equal(sign, SamlSignature.IsValid(xml, IdP));

        // The schema wants the signature right after the issuer.
        Assert.Equal(["Issuer", "Signature", "Subject", "Conditions", "AuthnStatement", "AttributeStatement"], TestData.Find(xml, "Assertion")!.ChildNodes.OfType<XmlElement>().Select(e => e.LocalName));
    }

    [Fact]
    public void Two_assertions_never_have_the_same_identifier()
    {
        var ids = Enumerable.Range(0, 20).Select(_ => TestData.Find(Write(TestData.Response()), "Assertion")!.GetAttribute("ID")).Distinct();
        Assert.Equal(20, ids.Count());
    }

    [Fact]
    public void A_failure_has_no_assertion_and_is_signed()
    {
        var xml = Write(TestData.Response() with { Assertion = null, Status = new(SamlConstants.StatusCodes.Responder, SamlConstants.StatusCodes.NoPassive, "Not signed in") });

        Assert.Null(TestData.Find(xml, "Assertion"));
        Assert.True(SamlSignature.IsValid(xml, IdP));
        Assert.Equal([SamlConstants.StatusCodes.Responder, SamlConstants.StatusCodes.NoPassive],
            xml.GetElementsByTagName("StatusCode", SamlConstants.Namespaces.Protocol).OfType<XmlElement>().Select(c => c.GetAttribute("Value")));
    }

    [Fact]
    public void A_failure_cannot_have_an_assertion()
        => Assert.Throws<InvalidOperationException>(() => Write(TestData.Response() with { Status = new(SamlConstants.StatusCodes.Responder) }));

    [Fact]
    public void An_assertion_encrypted_with_gcm_opens_with_the_key_of_the_application()
    {
        var xml = Write(TestData.Response(), encryption: TestData.AppCertificate);

        Assert.DoesNotContain("ana@example.com", xml.OuterXml, StringComparison.Ordinal);
        Assert.Null(TestData.Find(xml, "Assertion"));
        Assert.Equal(SamlEncryption.Aes256Gcm, TestData.Find(xml, "EncryptionMethod", SamlConstants.Namespaces.Encryption)!.GetAttribute("Algorithm"));

        var values = xml.GetElementsByTagName("CipherValue", SamlConstants.Namespaces.Encryption).OfType<XmlElement>().Select(v => Convert.FromBase64String(v.InnerText)).ToList();
        using var rsa = TestData.AppCertificate.GetRSAPrivateKey()!;
        using var aes = new AesGcm(rsa.Decrypt(values[0], RSAEncryptionPadding.OaepSHA1), 16);
        var content = new byte[values[1].Length - 28];
        aes.Decrypt(values[1].AsSpan(0, 12), values[1].AsSpan(12, content.Length), values[1].AsSpan(12 + content.Length), content);

        var assertion = TestData.Parse(Encoding.UTF8.GetString(content));
        Assert.True(SamlSignature.IsValid(assertion, IdP));
        Assert.Equal("ana@example.com", TestData.Find(assertion, "NameID")!.InnerText);
    }

    [Fact]
    public void An_assertion_encrypted_with_cbc_opens_with_the_implementation_of_dotnet_and_the_response_is_signed()
    {
        var xml = Write(TestData.Response(), encryption: TestData.AppCertificate, algorithm: SamlEncryptionAlgorithm.Aes256Cbc);
        Assert.True(SamlSignature.IsValid(xml, IdP));

        var data = TestData.Find(xml, "EncryptedData", SamlConstants.Namespaces.Encryption)!;
        var encrypted = new EncryptedData();
        encrypted.LoadXml(data);
        var key = Convert.FromBase64String(TestData.Find(data, "CipherValue", SamlConstants.Namespaces.Encryption)!.InnerText);
        using var rsa = TestData.AppCertificate.GetRSAPrivateKey()!;
        using var aes = Aes.Create();
        aes.Key = EncryptedXml.DecryptKey(key, rsa, useOAEP: true);
        var assertion = TestData.Parse(Encoding.UTF8.GetString(new EncryptedXml(xml.OwnerDocument).DecryptData(encrypted, aes)));

        Assert.True(SamlSignature.IsValid(assertion, IdP));
    }
}
