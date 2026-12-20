// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Lifecycle;

/// <summary>Installs the image as an administrator does: the first start, the setup page and an upgrade.</summary>
public sealed class InstallationTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task The_data_survives_a_new_container(Database database)
    {
        var name = database.ToString().ToLowerInvariant() + "-new";
        await using var volume = new VolumeBuilder().Build();
        await volume.CreateAsync(TestContext.Current.CancellationToken);
        OidcClient client;
        TestUser user;
        string refreshToken;
        ICollection<SecurityKey> keys;
        using var browser = new Browser(new Uri("http://localhost"));

        await using (var first = await installations.InstallAsync(database, name, volume, []))
        {
            browser.Address = first.Address;
            await SetUpAsync(first);
            var admin = await first.AdminAsync();
            user = await admin.CreateUserAsync();
            client = await admin.CreateClientAsync(["authorization_code"], new { allowOfflineAccess = true });
            refreshToken = (await client.SignInAsync(browser, user, "openid offline_access")).RefreshToken!;
            keys = (await first.DiscoveryAsync()).SigningKeys;
            await first.StopAsync();
        }

        await using var second = await installations.InstallAsync(database, name, volume, []);
        browser.Address = second.Address;
        client = client with { IdP = second };

        // The signing keys, the grants, the session of the browser and the administrator are still there.
        Assert.Equal(keys.Select(k => k.KeyId), (await second.DiscoveryAsync()).SigningKeys.Select(k => k.KeyId));
        (await client.TokenAsync("refresh_token", ("refresh_token", refreshToken))).Succeeded();
        var silent = await browser.OpenAsync(client.Request("openid", ("prompt", "none")).Url);
        Assert.NotNull(silent.IsApplication()["code"]);
        Assert.NotEqual("setup", (await browser.OpenAsync("/setup")).AppId);
        await second.AdminAsync();
    }

    /// <summary>Creates the administrator with the code of the log.</summary>
    private static async Task SetUpAsync(IdPInstallation idp)
    {
        using var browser = idp.OpenBrowser();
        var page = (await browser.OpenAsync("/")).Is("setup");
        (string, string)[] administrator = [("username", IdPInstallation.AdminUserName), ("password", IdPInstallation.AdminPassword), ("confirmPassword", IdPInstallation.AdminPassword)];
        (await browser.SubmitAsync(page, "/setup", [("code", "AAAA-BBBB-CCCC"), .. administrator])).Is("setup");
        var code = Regex.Match(await idp.LogAsync(), "setup code ([A-Z0-9-]{14})").Groups[1].Value;
        (await browser.SubmitAsync(page, "/setup", [("code", code), .. administrator])).Is("admin");
    }
}
