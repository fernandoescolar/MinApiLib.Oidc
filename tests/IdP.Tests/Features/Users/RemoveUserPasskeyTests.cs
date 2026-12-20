// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class RemoveUserPasskeyTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_passkey_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        var passkeyId = await TestData.AddPasskeyAsync(fixture, id);

        var response = await admin.Delete($"/api/admin/users/{id}/passkeys/{passkeyId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await admin.GetJson($"/api/admin/users/{id}")).GetProperty("passkeys").EnumerateArray());
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/users/missing/passkeys/AAAA");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>An id that is not base64url used to fail with an exception.</summary>
    [Theory]
    [InlineData("AAAA")]
    [InlineData("not*base64url!")]
    public async Task Returns_404_when_the_user_has_no_such_passkey(string passkeyId)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        await TestData.AddPasskeyAsync(fixture, id);

        var response = await admin.Delete($"/api/admin/users/{id}/passkeys/{passkeyId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single((await admin.GetJson($"/api/admin/users/{id}")).GetProperty("passkeys").EnumerateArray());
    }
}
