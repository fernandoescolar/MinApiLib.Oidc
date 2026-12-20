// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>The device authorization grant (RFC 8628).</summary>
public sealed class DeviceFlowTests(InstallationsFixture installations)
{
    private const string Grant = "urn:ietf:params:oauth:grant-type:device_code";

    [Theory, EveryDatabase("allow", "deny")]
    public async Task A_device_gets_tokens_when_the_user_allows_it_in_a_browser(Database database, string decision)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync();
        var device = await admin.CreateClientAsync([Grant], new { requireClientSecret = false });
        var start = (await device.PostAsync("/connect/deviceauthorization", ("scope", "openid orders.read"))).Succeeded();
        var code = start.Value("device_code")!;
        (await device.TokenAsync(Grant, ("device_code", code))).Failed("authorization_pending");
        (await device.TokenAsync(Grant, ("device_code", code))).Failed("slow_down");

        using var browser = idp.OpenBrowser();
        var page = await browser.OpenAsync(start.Value("verification_uri_complete")!);
        page = page.AppId == "login" ? await browser.SignInAsync(user, page) : page;
        page.Is("consent");
        await browser.SubmitAsync(page, "/device/consent", ("userCode", start.Value("user_code")!), ("button", decision), ("scopes", "openid"), ("scopes", "orders.read"));

        await Task.Delay(TimeSpan.FromSeconds(int.Parse(start.Value("interval")!) + 1), TestContext.Current.CancellationToken);
        var tokens = await device.TokenAsync(Grant, ("device_code", code));
        if (decision == "deny")
        {
            tokens.Failed("access_denied");
            return;
        }

        Assert.Equal(user.Id, (await idp.ValidateAsync(tokens.Succeeded().IdToken, device.Id, "JWT")).Subject);
        (await device.TokenAsync(Grant, ("device_code", code))).Failed("invalid_grant");
    }
}
