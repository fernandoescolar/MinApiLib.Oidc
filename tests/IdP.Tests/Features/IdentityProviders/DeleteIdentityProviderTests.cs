// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.IdentityProviders;

public sealed class DeleteIdentityProviderTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_provider_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();

        var response = await admin.Delete($"/api/admin/identity-providers/{alias}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Get($"/api/admin/identity-providers/{alias}")).StatusCode);
        // Its scheme is gone too: a challenge for it is an unknown provider.
        using var browser = fixture.CreateBrowser();
        var challenge = await browser.Get($"/external/challenge?scheme={alias}");
        Assert.StartsWith("/login?error=", challenge.Headers.Location?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_404_when_the_provider_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/identity-providers/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
