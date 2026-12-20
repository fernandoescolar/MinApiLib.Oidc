// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class CreatePasskeyCreationOptionsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_creation_options_for_the_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostRawJson("/api/account/passkeys/options", "{}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var options = await response.Json();
        Assert.False(string.IsNullOrEmpty(options.GetProperty("challenge").GetString()));
        Assert.Equal(userName, options.GetProperty("user").GetProperty("name").GetString());
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("idp.passkey.attestation=", StringComparison.Ordinal));
    }
}