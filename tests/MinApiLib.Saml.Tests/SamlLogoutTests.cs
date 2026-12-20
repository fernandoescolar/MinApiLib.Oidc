// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Tests;

public sealed class SamlLogoutTests
{
    private static readonly SamlLogoutRequest Request = new()
    {
        Issuer = TestData.IdP,
        Destination = "https://app.example/slo",
        IssueInstant = TestData.Now,
        NotOnOrAfter = TestData.Now.AddMinutes(5),
        NameId = new("ana", SamlConstants.NameIdFormats.Persistent),
        SessionIndexes = ["_1", "_2"]
    };

    [Fact]
    public void A_request_is_the_same_after_a_redirect()
    {
        var url = new SamlOutgoingMessage(Request.ToXml(), Request.Destination!, IsResponse: false).ToRedirectUrl(TestData.IdPCertificate);
        var message = SamlMessage.FromQuery(new Uri(url).Query);
        var read = SamlLogoutRequest.Read(message);

        Assert.True(message.IsSignedBy([TestData.IdPCertificate]));
        Assert.Equal(Request with { SessionIndexes = read.SessionIndexes }, read);
        Assert.Equal(Request.SessionIndexes, read.SessionIndexes);
    }

    [Fact]
    public void An_answer_is_the_same_after_a_form()
    {
        var response = new SamlLogoutResponse
        {
            Issuer = TestData.App,
            Destination = "https://idp.example/saml/logout",
            IssueInstant = TestData.Now,
            InResponseTo = Request.Id,
            Status = new(SamlConstants.StatusCodes.Success, SamlConstants.StatusCodes.PartialLogout, "Some")
        };
        var xml = response.ToXml();
        SamlSignature.Sign(xml, TestData.AppCertificate);

        var message = SamlMessage.FromForm(null, Convert.ToBase64String(Encoding.UTF8.GetBytes(xml.OuterXml)), "state");

        Assert.True(message.IsResponse);
        Assert.True(message.IsSignedBy([TestData.AppCertificate]));
        Assert.Equal(response, SamlLogoutResponse.Read(message));
    }

    [Fact]
    public void A_request_is_not_an_answer()
    {
        var url = new SamlOutgoingMessage(Request.ToXml(), Request.Destination!, IsResponse: false).ToRedirectUrl(TestData.IdPCertificate);
        Assert.Throws<SamlException>(() => SamlLogoutResponse.Read(SamlMessage.FromQuery(new Uri(url).Query)));
    }

    [Theory]
    [InlineData("saml:NameID", "saml:EncryptedID")]
    [InlineData("2030-05-06T07:08:09Z", "yesterday")]
    public void A_request_without_user_or_date_is_refused(string before, string after)
    {
        var xml = Request.ToXml().OuterXml.Replace(before, after, StringComparison.Ordinal);
        Assert.Throws<SamlException>(() => SamlLogoutRequest.Read(TestData.Post(xml)));
    }
}
