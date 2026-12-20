// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.TrustedIssuers;

public sealed class DeleteTrustedIssuerTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_issuer_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var issuer = TrustedIssuerTestData.NewIssuer();
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson("/api/admin/trusted-issuers", new { issuer, jwksUri = "https://keys.example/jwks" })).StatusCode);

        var response = await admin.Delete($"/api/admin/trusted-issuers?issuer={Uri.EscapeDataString(issuer)}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain((await admin.GetJson("/api/admin/trusted-issuers")).EnumerateArray(), i => i.GetProperty("issuer").GetString() == issuer);
    }

    [Theory]
    [InlineData("/api/admin/trusted-issuers?issuer=missing")]
    [InlineData("/api/admin/trusted-issuers")]
    public async Task Returns_404_when_the_issuer_does_not_exist(string url)
    {
        using var admin = await Browser.AdminAsync(fixture);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Delete(url)).StatusCode);
    }
}
