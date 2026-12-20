// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class RenamePasskeyTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_new_name()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var passkeyId = await TestData.AddPasskeyAsync(fixture, id);

        var response = await browser.PutJson($"/api/account/passkeys/{passkeyId}", new { name = "  Phone " });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var passkey = await response.Json();
        Assert.Equal(passkeyId, passkey.GetProperty("id").GetString());
        Assert.Equal("Phone", passkey.GetProperty("name").GetString());
        Assert.Equal("Phone", Assert.Single((await browser.GetJson("/api/account/me")).GetProperty("passkeys").EnumerateArray()).GetProperty("name").GetString());
    }

    [Fact]
    public async Task Returns_404_when_the_user_has_no_such_passkey()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PutJson("/api/account/passkeys/AAAAAAAAAAAAAAAAAAAAAA", new { name = "Phone" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"name":""}""")]
    public async Task Returns_400_when_there_is_no_name(string json)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var passkeyId = await TestData.AddPasskeyAsync(fixture, id, "Laptop");

        var response = await browser.PutRawJson($"/api/account/passkeys/{passkeyId}", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.Name", out _));
        Assert.Equal("Laptop", Assert.Single((await AccountTestData.FindUserAsync(fixture, id)).Passkeys).Name);
    }
}