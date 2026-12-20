// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Tests;

/// <summary>The certificates and messages of the tests.</summary>
internal static class TestData
{
    public const string IdP = "https://idp.example/saml/metadata";
    public const string App = "https://app.example/saml";
    public const string Acs = "https://app.example/saml/acs";

    public static readonly DateTimeOffset Now = new(2030, 5, 6, 7, 8, 9, TimeSpan.Zero);

    public static readonly X509Certificate2 IdPCertificate = NewCertificate("idp");
    public static readonly X509Certificate2 AppCertificate = NewCertificate("app");
    public static readonly X509Certificate2 OtherCertificate = NewCertificate("other");

    public static X509Certificate2 NewCertificate(string name, int keySize = 2048)
    {
        using var key = RSA.Create(keySize);
        var request = new CertificateRequest("CN=" + name, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
    }

    public static string AuthnRequest(string id = "_request", string issuer = App, string attributes = "", string content = "") =>
        $"""
        <samlp:AuthnRequest xmlns:samlp="urn:oasis:names:tc:SAML:2.0:protocol" xmlns:saml="urn:oasis:names:tc:SAML:2.0:assertion" ID="{id}" Version="2.0" IssueInstant="2030-05-06T07:08:09Z" {attributes}><saml:Issuer>{issuer}</saml:Issuer>{content}</samlp:AuthnRequest>
        """;

    public static XmlElement Parse(string xml)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(xml);
        return document.DocumentElement!;
    }

    public static string Signed(string xml, X509Certificate2 certificate)
    {
        var element = Parse(xml);
        SamlSignature.Sign(element, certificate);
        return element.OuterXml;
    }

    public static SamlMessage Post(string xml) => SamlMessage.FromForm(Convert.ToBase64String(Encoding.UTF8.GetBytes(xml)), null, null);

    public static string Deflate(string xml)
    {
        using var stream = new MemoryStream();
        using (var deflate = new DeflateStream(stream, CompressionLevel.Optimal))
        {
            deflate.Write(Encoding.UTF8.GetBytes(xml));
        }

        return Convert.ToBase64String(stream.ToArray());
    }

    public static SamlResponse Response(string? inResponseTo = "_request") => new()
    {
        Issuer = IdP,
        Destination = Acs,
        InResponseTo = inResponseTo,
        IssueInstant = Now,
        Assertion = new()
        {
            Audience = App,
            NameId = new("ana@example.com", SamlConstants.NameIdFormats.EmailAddress),
            AuthenticatedAt = Now.AddMinutes(-3),
            SessionIndex = "_session",
            AuthenticationContext = SamlConstants.AuthenticationContexts.PasswordProtectedTransport,
            Attributes = [new("email", ["ana@example.com"]), new("groups", ["a & b", "<c>"], SamlConstants.AttributeNameFormats.Basic, "Groups")]
        }
    };

    public static XmlElement? Find(XmlElement root, string name, string ns = SamlConstants.Namespaces.Assertion)
        => root.GetElementsByTagName(name, ns).OfType<XmlElement>().FirstOrDefault();
}
