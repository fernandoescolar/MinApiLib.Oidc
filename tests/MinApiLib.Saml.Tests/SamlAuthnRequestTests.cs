// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Tests;

public sealed class SamlAuthnRequestTests
{
    [Fact]
    public void It_reads_everything()
    {
        var request = SamlAuthnRequest.Read(TestData.Post(TestData.AuthnRequest(
            attributes: $"Destination=\"https://idp.example/sso\" AssertionConsumerServiceURL=\"{TestData.Acs}\" ProtocolBinding=\"{SamlConstants.Bindings.Post}\" ForceAuthn=\"true\" IsPassive=\"1\"",
            content: $"""
                <saml:Subject><saml:NameID>ana</saml:NameID></saml:Subject>
                <samlp:NameIDPolicy Format="{SamlConstants.NameIdFormats.Persistent}"/>
                <samlp:RequestedAuthnContext><saml:AuthnContextClassRef>a</saml:AuthnContextClassRef><saml:AuthnContextClassRef>b</saml:AuthnContextClassRef></samlp:RequestedAuthnContext>
                """)));

        Assert.Equal("_request", request.Id);
        Assert.Equal(TestData.App, request.Issuer);
        Assert.Equal("https://idp.example/sso", request.Destination);
        Assert.Equal(TestData.Acs, request.AssertionConsumerServiceUrl);
        Assert.Equal(SamlConstants.Bindings.Post, request.ProtocolBinding);
        Assert.Equal(SamlConstants.NameIdFormats.Persistent, request.NameIdFormat);
        Assert.Equal("ana", request.LoginHint);
        Assert.Equal(["a", "b"], request.AuthenticationContexts);
        Assert.True(request.ForceAuthn);
        Assert.True(request.IsPassive);
        Assert.Null(request.AssertionConsumerServiceIndex);
    }

    [Fact]
    public void What_is_not_there_has_no_value()
    {
        var request = SamlAuthnRequest.Read(TestData.Post(TestData.AuthnRequest(attributes: "AssertionConsumerServiceIndex=\"3\"")));

        Assert.Equal(3, request.AssertionConsumerServiceIndex);
        Assert.False(request.ForceAuthn);
        Assert.Empty(request.AuthenticationContexts);
    }

    public static TheoryData<string> Invalid => new()
    {
        TestData.AuthnRequest(issuer: string.Empty),
        TestData.AuthnRequest().Replace("AuthnRequest", "Other", StringComparison.Ordinal),
        TestData.AuthnRequest().Replace("\"2.0\"", "\"1.1\"", StringComparison.Ordinal),
        TestData.AuthnRequest().Replace("ID=\"_request\"", string.Empty, StringComparison.Ordinal),
        TestData.AuthnRequest().Replace("SAML:2.0:protocol", "SAML:9.0:protocol", StringComparison.Ordinal),
        TestData.AuthnRequest(attributes: "AssertionConsumerServiceIndex=\"-1\""),
        TestData.AuthnRequest(content: "<saml:Issuer>https://other.example</saml:Issuer>")
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void What_is_not_valid_is_refused(string xml) => Assert.Throws<SamlException>(() => SamlAuthnRequest.Read(TestData.Post(xml)));
}
