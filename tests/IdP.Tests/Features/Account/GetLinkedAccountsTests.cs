// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class GetLinkedAccountsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_providers_and_the_link_to_each()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var alias = TestData.NewName("idp");
        var created = await admin.PostJson("/api/admin/identity-providers", new
        {
            alias,
            displayName = "Corporate",
            authority = "https://login.example.com",
            clientId = "idp",
            clientSecret = "secret"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        try
        {
            var response = await admin.Get("/api/account/external");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var provider = Assert.Single((await response.Json()).EnumerateArray(), p => p.GetProperty("alias").GetString() == alias);
            Assert.False(provider.GetProperty("linked").GetBoolean());
            Assert.StartsWith($"/external/challenge?scheme={alias}&returnUrl=%2Faccount%2Flinked&mode=link&token=", provider.GetProperty("linkUrl").GetString(), StringComparison.Ordinal);
        }
        finally
        {
            await admin.Delete($"/api/admin/identity-providers/{alias}");
        }
    }

    [Fact]
    public async Task Returns_401_without_a_session()
    {
        using var anonymous = fixture.CreateBrowser();

        var response = await anonymous.Get("/api/account/external");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
