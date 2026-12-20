// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>Refresh tokens (RFC 6749), with the rotation of RFC 9700.</summary>
public sealed class RefreshTokenTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task A_refresh_token_works_once_and_its_reuse_ends_the_access(Database database)
    {
        var idp = await installations.GetAsync(database);
        var (client, user) = await CreateAsync(idp);
        var first = await client.SignInAsync(user, "openid offline_access orders.read");

        var second = (await client.TokenAsync("refresh_token", ("refresh_token", first.RefreshToken!))).Succeeded();

        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.Equal(user.Id, (await idp.ValidateAsync(second.IdToken, client.Id, "JWT")).Subject);
        (await client.TokenAsync("refresh_token", ("refresh_token", first.RefreshToken!))).Failed("invalid_grant");
        // Somebody else had it: the one of the client stops working too.
        (await client.TokenAsync("refresh_token", ("refresh_token", second.RefreshToken!))).Failed("invalid_grant");
    }

    [Theory, EveryDatabase]
    public async Task A_revoked_refresh_token_or_the_one_of_a_disabled_user_does_not_work(Database database)
    {
        var idp = await installations.GetAsync(database);
        var (client, user) = await CreateAsync(idp);
        var revoked = await client.SignInAsync(user, "openid offline_access");
        (await client.PostAsync("/connect/revocation", ("token", revoked.RefreshToken!), ("token_type_hint", "refresh_token"))).Succeeded();
        (await client.TokenAsync("refresh_token", ("refresh_token", revoked.RefreshToken!))).Failed("invalid_grant");

        var tokens = await client.SignInAsync(user, "openid offline_access");
        await (await idp.AdminAsync()).PutAsync("users/" + user.Id, new { enabled = false });

        (await client.TokenAsync("refresh_token", ("refresh_token", tokens.RefreshToken!))).Failed("invalid_grant");
    }

    private static async Task<(OidcClient Client, TestUser User)> CreateAsync(IdPInstallation idp)
    {
        var admin = await idp.AdminAsync();
        return (await admin.CreateClientAsync(["authorization_code"], new { allowOfflineAccess = true }), await admin.CreateUserAsync());
    }
}
