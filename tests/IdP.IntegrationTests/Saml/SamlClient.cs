// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Saml;

/// <summary>An application of SAML that is registered in an installation. It signs and checks with .NET, without the package of the IdP.</summary>
public sealed class SamlClient : IDisposable
{
    private const string RsaSha256 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256";

    private readonly IdPInstallation _idp;
    private readonly RSA _key = RSA.Create(2048);

    private SamlClient(IdPInstallation idp, string clientId) => (_idp, ClientId) = (idp, clientId);

    public string ClientId { get; }

    public string EntityId => $"https://{ClientId}.example.test";

    public string Acs => EntityId + "/acs";

    public string LogoutUrl => EntityId + "/logout";

    /// <summary>Registers the application with its metadata, as an administrator does in the console.</summary>
    public static async Task<SamlClient> RegisterAsync(IdPInstallation idp)
    {
        var admin = await idp.AdminAsync();
        var client = new SamlClient(idp, AdminApi.NewName("saml"));
        var request = new CertificateRequest("CN=" + client.ClientId, client._key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        var metadata = $"""
            <md:EntityDescriptor xmlns:md="urn:oasis:names:tc:SAML:2.0:metadata" entityID="{client.EntityId}">
              <md:SPSSODescriptor AuthnRequestsSigned="true" WantAssertionsSigned="true" protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol">
                <md:KeyDescriptor use="signing"><ds:KeyInfo xmlns:ds="http://www.w3.org/2000/09/xmldsig#"><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(certificate.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo></md:KeyDescriptor>
                <md:SingleLogoutService Binding="urn:oasis:names:tc:SAML:2.0:bindings:HTTP-Redirect" Location="{client.LogoutUrl}"/>
                <md:AssertionConsumerService Binding="urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST" Location="{client.Acs}" index="0" isDefault="true"/>
              </md:SPSSODescriptor>
            </md:EntityDescriptor>
            """;
        var settings = (await admin.PostAsync("saml/read-metadata", new { xml = metadata })).Body;
        await admin.PostAsync("clients", new { clientId = client.ClientId, clientName = "SAML application", protocolType = "saml2p", saml = settings });
        return client;
    }

    /// <summary>The address that asks the server to sign the user in.</summary>
    public string SignInUrl(string id, string relayState) => Signed("/saml/sso", "SAMLRequest", relayState,
        $"""<samlp:AuthnRequest xmlns:samlp="urn:oasis:names:tc:SAML:2.0:protocol" xmlns="urn:oasis:names:tc:SAML:2.0:assertion" ID="{id}" Version="2.0" IssueInstant="{Now}"><Issuer>{EntityId}</Issuer></samlp:AuthnRequest>""");

    public string SignOutUrl(string id, XmlElement assertion) => Signed("/saml/logout", "SAMLRequest", "bye",
        $"""<samlp:LogoutRequest xmlns:samlp="urn:oasis:names:tc:SAML:2.0:protocol" xmlns="urn:oasis:names:tc:SAML:2.0:assertion" ID="{id}" Version="2.0" IssueInstant="{Now}"><Issuer>{EntityId}</Issuer>{Find(assertion, "NameID").OuterXml}<samlp:SessionIndex>{Find(assertion, "AuthnStatement").GetAttribute("SessionIndex")}</samlp:SessionIndex></samlp:LogoutRequest>""");

    public string SignedOutUrl(string inResponseTo) => Signed("/saml/logout", "SAMLResponse", null,
        $"""<samlp:LogoutResponse xmlns:samlp="urn:oasis:names:tc:SAML:2.0:protocol" xmlns="urn:oasis:names:tc:SAML:2.0:assertion" ID="_{Guid.NewGuid():N}" InResponseTo="{inResponseTo}" Version="2.0" IssueInstant="{Now}"><Issuer>{EntityId}</Issuer><samlp:Status><samlp:StatusCode Value="urn:oasis:names:tc:SAML:2.0:status:Success"/></samlp:Status></samlp:LogoutResponse>""");

    /// <summary>The assertion that the page posts, after the checks that an application makes.</summary>
    public async Task<XmlElement> ReadAssertionAsync(BrowserPage page, string requestId, string relayState)
    {
        Assert.True(page.Html.Contains("SAMLResponse", StringComparison.Ordinal), $"Expected an assertion, at {page.Url} ({page.Status}): {page.AppId}");
        Assert.Contains($"action=\"{Acs}\"", page.Html, StringComparison.Ordinal);
        Assert.Contains($"name=\"RelayState\" value=\"{relayState}\"", page.Html, StringComparison.Ordinal);
        var response = Parse(Encoding.UTF8.GetString(Convert.FromBase64String(Regex.Match(page.Html, "name=\"SAMLResponse\" value=\"([^\"]+)\"").Groups[1].Value)));
        Assert.Equal(requestId, response.GetAttribute("InResponseTo"));
        Assert.Equal(Acs, response.GetAttribute("Destination"));

        var assertion = Find(response, "Assertion");
        var signed = new SignedXml(assertion);
        signed.LoadXml(Find(assertion, "Signature"));
        Assert.Equal("#" + assertion.GetAttribute("ID"), Assert.Single(signed.SignedInfo!.References.Cast<Reference>()).Uri);
        var certificate = await CertificateAsync();
        Assert.True(signed.CheckSignature(certificate, verifySignatureOnly: true));
        Assert.Equal(EntityId, Find(assertion, "Audience").InnerText);
        return assertion;
    }

    /// <summary>The message of a redirect to the application, after checking its signature.</summary>
    public async Task<XmlElement> ReadRedirectAsync(BrowserPage page, string parameter)
    {
        Assert.True(page.Url.GetLeftPart(UriPartial.Path) == LogoutUrl, $"Expected the application, at {page.Url} ({page.Status}): {page.AppId}");
        var query = page.Url.Query.TrimStart('?');
        var end = query.IndexOf("&Signature=", StringComparison.Ordinal);
        using var key = (await CertificateAsync()).GetRSAPublicKey()!;
        Assert.True(key.VerifyData(Encoding.ASCII.GetBytes(query[..end]), Convert.FromBase64String(page["Signature"]!), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

        await using var deflate = new DeflateStream(new MemoryStream(Convert.FromBase64String(page[parameter]!)), CompressionMode.Decompress);
        using var reader = new StreamReader(deflate);
        return Parse(await reader.ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    public static XmlElement Find(XmlElement root, string name) => root.GetElementsByTagName(name, "*").OfType<XmlElement>().First();

    public void Dispose() => _key.Dispose();

    private static string Now => DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private async Task<X509Certificate2> CertificateAsync()
    {
        var metadata = Parse(await _idp.Http.GetStringAsync(new Uri(_idp.Address, "/saml/metadata"), TestContext.Current.CancellationToken));
        return X509CertificateLoader.LoadCertificate(Convert.FromBase64String(Find(metadata, "X509Certificate").InnerText));
    }

    private string Signed(string path, string parameter, string? relayState, string xml)
    {
        using var content = new MemoryStream();
        using (var deflate = new DeflateStream(content, CompressionLevel.Optimal, leaveOpen: true))
        {
            deflate.Write(Encoding.UTF8.GetBytes(xml));
        }

        var query = $"{parameter}={Uri.EscapeDataString(Convert.ToBase64String(content.ToArray()))}"
            + (relayState == null ? string.Empty : "&RelayState=" + Uri.EscapeDataString(relayState))
            + "&SigAlg=" + Uri.EscapeDataString(RsaSha256);
        var signature = _key.SignData(Encoding.ASCII.GetBytes(query), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{path}?{query}&Signature={Uri.EscapeDataString(Convert.ToBase64String(signature))}";
    }

    private static XmlElement Parse(string xml)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(xml);
        return document.DocumentElement!;
    }
}
