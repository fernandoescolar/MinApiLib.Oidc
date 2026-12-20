// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Tests;

/// <summary>The known attacks against the signatures of SAML.</summary>
public sealed class SamlSignatureTests
{
    private static readonly X509Certificate2[] Trusted = [TestData.AppCertificate];

    private static string Signed(string id = "_request") => TestData.Signed(TestData.AuthnRequest(id), TestData.AppCertificate);

    private static bool IsValid(string xml) => TestData.Post(xml).IsSignedBy(Trusted);

    private static string SignatureOf(string xml) => TestData.Find(TestData.Parse(xml), "Signature", SamlConstants.Namespaces.Signature)!.OuterXml;

    [Fact]
    public void A_signed_message_is_valid_for_its_certificate_only()
    {
        var message = TestData.Post(Signed());

        Assert.True(message.IsSigned);
        Assert.True(message.IsSignedBy(Trusted));
        Assert.True(message.IsSignedBy([TestData.OtherCertificate, TestData.AppCertificate]));
        Assert.False(message.IsSignedBy([TestData.OtherCertificate]));
        Assert.False(message.IsSignedBy([]));
    }

    [Fact]
    public void A_message_without_signature_is_not_valid()
    {
        Assert.False(TestData.Post(TestData.AuthnRequest()).IsSigned);
        Assert.False(IsValid(TestData.AuthnRequest()));
    }

    [Fact]
    public void The_key_that_the_signature_brings_is_not_trusted()
        => Assert.False(IsValid(TestData.Signed(TestData.AuthnRequest(), TestData.OtherCertificate)));

    [Theory]
    [InlineData("https://app.example/saml<", "https://evil.example/saml<")]
    [InlineData("2030-05-06", "2031-05-06")]
    [InlineData("</samlp:AuthnRequest>", "<samlp:Extensions/></samlp:AuthnRequest>")]
    public void A_message_that_changed_is_not_valid(string before, string after)
    {
        var signed = Signed();
        Assert.Contains(before, signed, StringComparison.Ordinal);

        Assert.False(IsValid(signed.Replace(before, after, StringComparison.Ordinal)));
    }

    [Fact]
    public void A_comment_does_not_cut_a_value()
    {
        // The signature does not cover comments. What is read must be the whole text, not only the part before one.
        var signed = TestData.Signed(TestData.AuthnRequest(issuer: "https://app.example.evil.example"), TestData.AppCertificate);
        var message = TestData.Post(signed.Replace("https://app.example.evil", "https://app.example<!-- -->.evil", StringComparison.Ordinal));

        Assert.Equal("https://app.example.evil.example", SamlAuthnRequest.Read(message).Issuer);
    }

    [Fact]
    public void Wrapping_the_signed_message_inside_a_false_one_is_not_valid()
    {
        // XSW1: the false one has the signature of the true one, which is inside.
        var signed = Signed();
        var wrapped = TestData.AuthnRequest("_evil", content: SignatureOf(signed) + $"<samlp:Extensions>{signed}</samlp:Extensions>");

        Assert.False(IsValid(wrapped));
    }

    [Fact]
    public void Wrapping_with_the_same_identifier_is_not_valid()
    {
        // XSW2: both have the identifier, so the reference could be of any.
        var signed = Signed();
        var wrapped = TestData.AuthnRequest(content: SignatureOf(signed) + $"<samlp:Extensions>{signed}</samlp:Extensions>");

        Assert.False(IsValid(wrapped));
    }

    [Fact]
    public void Hiding_the_signed_message_in_the_signature_is_not_valid()
    {
        // XSW with an Object: the true one is inside the signature itself.
        var signed = Signed();
        var signature = SignatureOf(signed).Replace("</Signature>", $"<Object>{signed}</Object></Signature>", StringComparison.Ordinal);
        Assert.Contains("<Object>", signature, StringComparison.Ordinal);

        Assert.False(IsValid(TestData.AuthnRequest(content: signature)));
        Assert.False(IsValid(TestData.AuthnRequest("_evil", content: signature)));
    }

    [Fact]
    public void Another_element_with_the_same_identifier_is_not_valid()
    {
        var element = TestData.Parse(TestData.AuthnRequest(content: "<samlp:Extensions id=\"_request\"/>"));
        SamlSignature.Sign(element, TestData.AppCertificate);

        Assert.False(IsValid(element.OuterXml));
    }

    [Fact]
    public void Two_signatures_are_not_valid()
    {
        var signed = Signed();
        Assert.False(IsValid(signed.Replace("</samlp:AuthnRequest>", SignatureOf(signed) + "</samlp:AuthnRequest>", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("http://www.w3.org/2000/09/xmldsig#rsa-sha1", "http://www.w3.org/2001/04/xmlenc#sha256", true)]
    [InlineData("http://www.w3.org/2001/04/xmldsig-more#rsa-sha256", "http://www.w3.org/2000/09/xmldsig#sha1", true)]
    [InlineData("http://www.w3.org/2001/04/xmldsig-more#rsa-sha256", "http://www.w3.org/2001/04/xmlenc#sha256", false)]
    [InlineData("http://www.w3.org/2001/04/xmldsig-more#rsa-sha256", "http://www.w3.org/2001/04/xmlenc#sha256", true, "")]
    public void Weak_algorithms_partial_signatures_and_whole_document_references_are_not_valid(string signatureMethod, string digest, bool enveloped, string? uri = null)
    {
        var element = TestData.Parse(TestData.AuthnRequest());
        using var key = TestData.AppCertificate.GetRSAPrivateKey()!;
        var signed = new SignedXml(element) { SigningKey = key };
        signed.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
        signed.SignedInfo.SignatureMethod = signatureMethod;
        var reference = new Reference(uri ?? "#_request") { DigestMethod = digest };
        reference.AddTransform(enveloped ? new XmlDsigEnvelopedSignatureTransform() : new XmlDsigC14NTransform());
        signed.AddReference(reference);
        signed.ComputeSignature();
        element.AppendChild(element.OwnerDocument.ImportNode(signed.GetXml(), deep: true));

        Assert.False(IsValid(element.OuterXml));
    }

    [Fact]
    public void A_transform_that_chooses_what_is_signed_is_not_valid()
    {
        var element = TestData.Parse(TestData.AuthnRequest());
        using var key = TestData.AppCertificate.GetRSAPrivateKey()!;
        var signed = new SignedXml(element) { SigningKey = key };
        signed.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
        signed.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;
        var reference = new Reference("#_request") { DigestMethod = SignedXml.XmlDsigSHA256Url };
        var nothing = new XmlDocument();
        nothing.LoadXml("<XPath>false()</XPath>");
        var transform = new XmlDsigXPathTransform();
        transform.LoadInnerXml(nothing.ChildNodes);
        reference.AddTransform(transform);
        signed.AddReference(reference);
        signed.ComputeSignature();
        element.AppendChild(element.OwnerDocument.ImportNode(signed.GetXml(), deep: true));

        Assert.False(IsValid(element.OuterXml));
    }

    [Fact]
    public void A_signature_with_the_public_key_as_a_secret_is_not_valid()
    {
        // HMAC with what everybody knows.
        var element = TestData.Parse(TestData.AuthnRequest());
        var signed = new SignedXml(element);
        signed.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
        var reference = new Reference("#_request") { DigestMethod = SignedXml.XmlDsigSHA256Url };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        signed.AddReference(reference);
        using var hmac = new HMACSHA256(TestData.AppCertificate.RawData);
        signed.ComputeSignature(hmac);
        element.AppendChild(element.OwnerDocument.ImportNode(signed.GetXml(), deep: true));

        Assert.False(IsValid(element.OuterXml));
    }

    [Fact]
    public void A_broken_signature_is_not_valid()
    {
        const string broken = "<Signature xmlns=\"http://www.w3.org/2000/09/xmldsig#\"/>";
        Assert.False(IsValid(TestData.AuthnRequest(content: broken)));
    }
}
