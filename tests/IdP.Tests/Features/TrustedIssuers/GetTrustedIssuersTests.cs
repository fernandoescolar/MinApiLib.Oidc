// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.TrustedIssuers;

public sealed class GetTrustedIssuersTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_issuers()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var issuer = TrustedIssuerTestData.NewIssuer();
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson("/api/admin/trusted-issuers", new { issuer, jwksUri = "https://keys.example/jwks", allowedScopes = new[] { "orders.read" } })).StatusCode);

        var response = await admin.Get("/api/admin/trusted-issuers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = Assert.Single((await response.Json()).EnumerateArray(), i => i.GetProperty("issuer").GetString() == issuer);
        Assert.Equal("subjectId", saved.GetProperty("subjectType").GetString());
        Assert.Equal("orders.read", Assert.Single(saved.GetProperty("allowedScopes").EnumerateArray()).GetString());
    }
}
