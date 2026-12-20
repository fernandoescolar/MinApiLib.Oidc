// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Tests;

/// <summary>The bindings, and what comes in them from people that are not an application.</summary>
public sealed class SamlMessageTests
{
    [Fact]
    public void A_redirect_goes_and_comes_back()
    {
        var url = new SamlOutgoingMessage(TestData.Parse(TestData.AuthnRequest()), "https://idp.example/sso?tenant=1", IsResponse: false, "a b&c").ToRedirectUrl(TestData.AppCertificate);

        Assert.StartsWith("https://idp.example/sso?tenant=1&SAMLRequest=", url, StringComparison.Ordinal);
        var message = SamlMessage.FromQuery(new Uri(url).Query);
        Assert.Equal("a b&c", message.RelayState);
        Assert.False(message.IsResponse);
        Assert.True(message.IsSigned);
        Assert.True(message.IsSignedBy([TestData.OtherCertificate, TestData.AppCertificate]));
        Assert.False(message.IsSignedBy([TestData.OtherCertificate]));
        Assert.Equal("_request", SamlAuthnRequest.Read(message).Id);
    }

    [Fact]
    public void The_signature_of_a_redirect_is_of_the_text_as_the_application_wrote_it()
    {
        // .NET writes the escapes in capital letters, and others do not.
        var query = $"SAMLRequest={HttpUtility.UrlEncode(TestData.Deflate(TestData.AuthnRequest()))}&RelayState=%c3%b1&SigAlg=http%3a%2f%2fwww.w3.org%2f2001%2f04%2fxmldsig-more%23rsa-sha512";
        using var key = TestData.AppCertificate.GetRSAPrivateKey()!;
        var signature = key.SignData(Encoding.ASCII.GetBytes(query), HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1);

        var message = SamlMessage.FromQuery($"?{query}&Signature={HttpUtility.UrlEncode(Convert.ToBase64String(signature))}");

        Assert.True(message.IsSignedBy([TestData.AppCertificate]));
        Assert.Equal("ñ", message.RelayState);
    }

    [Theory]
    [InlineData("RelayState=state", "RelayState=other")]
    [InlineData("rsa-sha256", "rsa-sha512")]
    [InlineData("&RelayState=state", "")]
    public void A_redirect_that_changed_is_not_signed(string before, string after)
    {
        var url = new SamlOutgoingMessage(TestData.Parse(TestData.AuthnRequest()), "https://idp.example/sso", IsResponse: false, "state").ToRedirectUrl(TestData.AppCertificate);
        var query = new Uri(url).Query;
        Assert.Contains(before, query, StringComparison.Ordinal);

        Assert.False(SamlMessage.FromQuery(query.Replace(before, after, StringComparison.Ordinal)).IsSignedBy([TestData.AppCertificate]));
    }

    [Fact]
    public void A_redirect_with_another_message_is_not_signed()
    {
        var url = new SamlOutgoingMessage(TestData.Parse(TestData.AuthnRequest()), "https://idp.example/sso", IsResponse: false).ToRedirectUrl(TestData.AppCertificate);
        var query = HttpUtility.ParseQueryString(new Uri(url).Query);
        query["SAMLRequest"] = TestData.Deflate(TestData.AuthnRequest(issuer: "https://evil.example"));

        Assert.False(SamlMessage.FromQuery(query.ToString()).IsSignedBy([TestData.AppCertificate]));
    }

    [Fact]
    public void Sha1_does_not_sign_a_redirect()
    {
        var query = $"SAMLRequest={Uri.EscapeDataString(TestData.Deflate(TestData.AuthnRequest()))}&SigAlg={Uri.EscapeDataString("http://www.w3.org/2000/09/xmldsig#rsa-sha1")}";
        using var key = TestData.AppCertificate.GetRSAPrivateKey()!;
#pragma warning disable CA5350 // It is the attack.
        var signature = key.SignData(Encoding.ASCII.GetBytes(query), HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1);
#pragma warning restore CA5350

        Assert.False(SamlMessage.FromQuery($"{query}&Signature={Uri.EscapeDataString(Convert.ToBase64String(signature))}").IsSignedBy([TestData.AppCertificate]));
    }

    [Fact]
    public void A_short_key_does_not_sign()
    {
        using var weak = TestData.NewCertificate("weak", 1024);
        var url = new SamlOutgoingMessage(TestData.Parse(TestData.AuthnRequest()), "https://idp.example/sso", IsResponse: false).ToRedirectUrl(weak);

        Assert.False(SamlMessage.FromQuery(new Uri(url).Query).IsSignedBy([weak]));
        Assert.False(TestData.Post(TestData.Signed(TestData.AuthnRequest(), weak)).IsSignedBy([weak]));
    }

    [Theory]
    [InlineData("SAMLRequest")]
    [InlineData("RelayState")]
    [InlineData("Signature")]
    public void A_parameter_twice_is_refused(string name)
    {
        // Two programs could read a different one each.
        var url = new SamlOutgoingMessage(TestData.Parse(TestData.AuthnRequest()), "https://idp.example/sso", IsResponse: false, "state").ToRedirectUrl(TestData.AppCertificate);

        Assert.Throws<SamlException>(() => SamlMessage.FromQuery($"{new Uri(url).Query}&{name}=other"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("?RelayState=x")]
    [InlineData("?SAMLRequest=")]
    [InlineData("?SAMLRequest=%%%")]
    [InlineData("?SAMLRequest=AAAA&SAMLResponse=AAAA")]
    [InlineData("?SAMLRequest=bm90IGRlZmxhdGU=")]
    public void What_is_not_a_message_is_refused(string query) => Assert.Throws<SamlException>(() => SamlMessage.FromQuery(query));

    [Fact]
    public void A_small_message_that_grows_a_lot_is_refused()
    {
        var bomb = TestData.Deflate(new string(' ', 50_000_000));
        Assert.True(bomb.Length < 100_000);

        Assert.Throws<SamlException>(() => SamlMessage.FromQuery("SAMLRequest=" + Uri.EscapeDataString(bomb)));
    }

    [Fact]
    public void Entities_do_not_read_files_nor_expand()
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, "secret");
            var external = $"<!DOCTYPE r [<!ENTITY x SYSTEM \"file://{file}\">]>" + TestData.AuthnRequest(issuer: "&x;");
            const string laughs = "<!DOCTYPE r [<!ENTITY a \"ha\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\">]>";

            Assert.Throws<SamlException>(() => TestData.Post(external));
            Assert.Throws<SamlException>(() => TestData.Post(laughs + TestData.AuthnRequest(issuer: "&b;")));
            Assert.Throws<SamlException>(() => SamlServiceProviderMetadata.Read(external));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void A_relay_state_without_end_is_refused()
        => Assert.Throws<SamlException>(() => SamlMessage.FromForm(Convert.ToBase64String(Encoding.UTF8.GetBytes(TestData.AuthnRequest())), null, new string('x', 5000)));

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,x")]
    [InlineData("/relative")]
    public void A_message_only_goes_to_a_web_address(string destination)
        => Assert.Throws<SamlException>(() => new SamlOutgoingMessage(TestData.Parse(TestData.AuthnRequest()), destination, IsResponse: true));

    [Fact]
    public void The_page_that_posts_escapes_what_others_wrote()
    {
        var page = new SamlOutgoingMessage(TestData.Parse(TestData.AuthnRequest()), "https://app.example/acs?a=1&b=\"2", IsResponse: true, "\"><script>alert(1)</script>").ToPostPage();

        Assert.DoesNotContain("<script>alert", page.Html, StringComparison.Ordinal);
        Assert.Contains("action=\"https://app.example/acs?a=1&amp;b=&quot;2\"", page.Html, StringComparison.Ordinal);
        Assert.Contains("name=\"SAMLResponse\"", page.Html, StringComparison.Ordinal);

        var script = page.Html.Split("<script>")[1].Split("</script>")[0];
        Assert.Contains(Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script))), SamlPostPage.ContentSecurityPolicy, StringComparison.Ordinal);
    }
}
