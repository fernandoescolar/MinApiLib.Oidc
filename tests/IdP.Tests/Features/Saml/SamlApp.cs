// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

/// <summary>An application of SAML that is registered in the server: it sends messages and reads the answers as a real one would.</summary>
internal sealed class SamlApp
{
    public const string IdP = "http://localhost/saml/metadata";
    public const string SignInUrl = "http://localhost/saml/sso";
    public const string LogoutEndpoint = "http://localhost/saml/logout";

    public static readonly X509Certificate2 Certificate = NewCertificate();
    public static readonly X509Certificate2 OtherCertificate = NewCertificate();

    private SamlApp(string clientId) => ClientId = clientId;

    public string ClientId { get; }

    public string EntityId => $"https://{ClientId}.example.com/saml";

    public string Acs => EntityId + "/acs";

    public string LogoutUrl => EntityId + "/logout";

    public static X509Certificate2 NewCertificate(int keySize = 2048)
    {
        using var key = RSA.Create(keySize);
        var request = new CertificateRequest("CN=app", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
    }

    /// <summary>The body that registers an application.</summary>
    public static JsonObject Body(string clientId, Action<JsonObject>? change = null)
    {
        var app = new SamlApp(clientId);
        var saml = new JsonObject
        {
            ["entityId"] = app.EntityId,
            ["consumerServices"] = new JsonArray(new JsonObject { ["url"] = app.Acs, ["index"] = 0 }, new JsonObject { ["url"] = app.Acs + "2", ["index"] = 5 }),
            ["logoutUrl"] = app.LogoutUrl,
            ["signingCertificates"] = new JsonArray(Convert.ToBase64String(Certificate.RawData)),
            ["attributes"] = new JsonArray(Attribute("email", "mail"), Attribute("preferred_username", "login"), Attribute("role", "role"))
        };
        change?.Invoke(saml);
        return new JsonObject { ["clientId"] = clientId, ["clientName"] = "App " + clientId, ["protocolType"] = "saml2p", ["saml"] = saml };
    }

    public static JsonObject Attribute(string claim, string name) => new() { ["claim"] = claim, ["name"] = name };

    public static async Task<SamlApp> CreateAsync(HttpClient admin, Action<JsonObject>? change = null)
    {
        var clientId = TestData.NewName("saml");
        var response = await admin.PostJson("/api/admin/clients", Body(clientId, change));
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Text());
        return new(clientId);
    }

    public XmlElement AuthnRequest(string id = "_request", string attributes = "", string content = "", string? issuer = null) => Parse(
        $"""
        <samlp:AuthnRequest xmlns:samlp="urn:oasis:names:tc:SAML:2.0:protocol" xmlns:saml="urn:oasis:names:tc:SAML:2.0:assertion" ID="{id}" Version="2.0" IssueInstant="{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}" {attributes}><saml:Issuer>{issuer ?? EntityId}</saml:Issuer>{content}</samlp:AuthnRequest>
        """);

    public static string Contexts(params string[] contexts)
        => "<samlp:RequestedAuthnContext>" + string.Concat(contexts.Select(c => $"<saml:AuthnContextClassRef>{c}</saml:AuthnContextClassRef>")) + "</samlp:RequestedAuthnContext>";

    public static string NameIdPolicy(string format) => $"<samlp:NameIDPolicy Format=\"{format}\"/>";

    /// <summary>The path of the redirect that takes the message to the server.</summary>
    public static string Redirect(XmlElement xml, string url = SignInUrl, bool isResponse = false, string? relayState = null, bool signed = true, X509Certificate2? certificate = null)
    {
        var address = new SamlOutgoingMessage(xml, url, isResponse, relayState).ToRedirectUrl(certificate ?? Certificate);
        var path = new Uri(address).PathAndQuery;
        return signed ? path : path[..path.IndexOf("&SigAlg=", StringComparison.Ordinal)];
    }

    /// <summary>Posts the message to the server, as a page of the application does.</summary>
    public static Task<HttpResponseMessage> PostAsync(HttpClient browser, string path, XmlElement xml, string parameter = "SAMLRequest", string? relayState = null)
    {
        var form = new Dictionary<string, string> { [parameter] = Convert.ToBase64String(Encoding.UTF8.GetBytes(xml.OuterXml)) };
        if (relayState != null)
        {
            form["RelayState"] = relayState;
        }

        return browser.PostForm(path, form);
    }

    /// <summary>Sends the request and goes on until the server answers something else than a redirect of its own.</summary>
    public static async Task<HttpResponseMessage> FollowAsync(HttpClient browser, HttpResponseMessage response)
    {
        while (response.StatusCode == HttpStatusCode.Redirect && Path(response).StartsWith("/saml/", StringComparison.Ordinal))
        {
            response = await browser.Get(Path(response));
        }

        return response;
    }

    public async Task<HttpResponseMessage> SignInAsync(HttpClient browser, string attributes = "", string content = "", string? relayState = null)
        => await FollowAsync(browser, await browser.Get(Redirect(AuthnRequest(attributes: attributes, content: content), relayState: relayState)));

    /// <summary>Where a redirect of the server goes.</summary>
    public static string Path(HttpResponseMessage response)
    {
        var location = response.Headers.Location!;
        return location.IsAbsoluteUri && location.Host != "localhost" ? location.AbsoluteUri : location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
    }

    public static XmlElement Parse(string xml)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(xml);
        return document.DocumentElement!;
    }

    public static XmlElement? Find(XmlElement root, string name) => root.GetElementsByTagName(name, "*").OfType<XmlElement>().FirstOrDefault();

    /// <summary>The certificates in the metadata of the server.</summary>
    public static async Task<List<X509Certificate2>> CertificatesAsync(HttpClient browser)
    {
        var metadata = Parse(await (await browser.Get("/saml/metadata")).Text());
        return metadata.GetElementsByTagName("X509Certificate", "*").OfType<XmlElement>()
            .Select(c => X509CertificateLoader.LoadCertificate(Convert.FromBase64String(c.InnerText))).ToList();
    }

    /// <summary>Reads the page that posts the answer to the application.</summary>
    public static async Task<(string Url, XmlElement Xml, string? RelayState)> PostedAsync(HttpResponseMessage response, string parameter = "SAMLResponse")
    {
        var html = await response.Text();
        Assert.True(response.StatusCode == HttpStatusCode.OK && html.Contains(parameter, StringComparison.Ordinal), $"{response.StatusCode} {response.Headers.Location} {html}");
        string? Value(string pattern) => Regex.Match(html, pattern) is { Success: true } match ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;
        return (Value("action=\"([^\"]+)\"")!, Parse(Encoding.UTF8.GetString(Convert.FromBase64String(Value($"name=\"{parameter}\" value=\"([^\"]+)\"")!))), Value("name=\"RelayState\" value=\"([^\"]+)\""));
    }

    /// <summary>The assertion of the answer, once its signature is checked.</summary>
    public static async Task<XmlElement> AssertionAsync(HttpClient browser, HttpResponseMessage response)
    {
        var (_, xml, _) = await PostedAsync(response);
        Assert.Equal(SamlConstants.StatusCodes.Success, Find(xml, "StatusCode")!.GetAttribute("Value"));
        var assertion = Find(xml, "Assertion")!;
        Assert.True(SamlSignature.IsValid(assertion, await CertificatesAsync(browser)));
        return assertion;
    }

    /// <summary>The detail of an answer without an assertion.</summary>
    public static async Task<string> RefusalAsync(HttpResponseMessage response)
    {
        var (_, xml, _) = await PostedAsync(response);
        Assert.Null(Find(xml, "Assertion"));
        Assert.Null(Find(xml, "EncryptedAssertion"));
        return xml.GetElementsByTagName("StatusCode", "*").OfType<XmlElement>().Last().GetAttribute("Value");
    }

    public static async Task AssertErrorPageAsync(HttpResponseMessage response, string description)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("error", appId);
        Assert.Contains(description, model.GetProperty("errorDescription").GetString(), StringComparison.Ordinal);
    }

    public static string NameId(XmlElement assertion) => Find(assertion, "NameID")!.InnerText;

    public static string SessionIndex(XmlElement assertion) => Find(assertion, "AuthnStatement")!.GetAttribute("SessionIndex");

    public static string[] Values(XmlElement assertion, string attribute)
        => assertion.GetElementsByTagName("Attribute", "*").OfType<XmlElement>().Where(a => a.GetAttribute("Name") == attribute)
            .SelectMany(a => a.GetElementsByTagName("AttributeValue", "*").OfType<XmlElement>()).Select(v => v.InnerText).ToArray();

    public XmlElement LogoutRequest(string nameId, string? sessionIndex = null, DateTimeOffset? at = null, DateTimeOffset? notOnOrAfter = null, string id = "_logout") => new SamlLogoutRequest
    {
        Id = id,
        Issuer = EntityId,
        Destination = LogoutEndpoint,
        IssueInstant = at ?? DateTimeOffset.UtcNow,
        NotOnOrAfter = notOnOrAfter,
        NameId = new(nameId, SamlConstants.NameIdFormats.Persistent),
        SessionIndexes = sessionIndex == null ? [] : [sessionIndex]
    }.ToXml();

    public XmlElement LogoutResponse(string inResponseTo) => new SamlLogoutResponse
    {
        Issuer = EntityId,
        Destination = LogoutEndpoint,
        IssueInstant = DateTimeOffset.UtcNow,
        InResponseTo = inResponseTo,
        Status = SamlStatus.Success
    }.ToXml();

    /// <summary>The message in a redirect of the server to an application, with its signature checked.</summary>
    public static async Task<SamlMessage> SentAsync(HttpClient browser, HttpResponseMessage response, string url)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith(url + "?", Path(response), StringComparison.Ordinal);
        var message = SamlMessage.FromQuery(new Uri(Path(response)).Query);
        Assert.True(message.IsSignedBy(await CertificatesAsync(browser)));
        return message;
    }
}
