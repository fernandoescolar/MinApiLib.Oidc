// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>A client asks for a stronger sign-in with <c>acr_values</c>.</summary>
public sealed class StepUpTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task A_session_with_a_password_is_asked_for_the_second_factor(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync();
        var client = await admin.CreateClientAsync(["authorization_code"]);
        var request = client.Request("openid", ("acr_values", "mfa"));
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(user);
        Assert.Contains("second factor", (await browser.SignInAsync(user, await browser.OpenAsync(request.Url))).Is("login").Model.GetProperty("error").GetString(), StringComparison.Ordinal);

        var account = (await browser.OpenAsync("/account")).Is("account");
        var key = (await browser.CallAsync(account, HttpMethod.Post, "/api/account/totp/setup", new { })).Succeeded().Value("sharedKey")!;
        (await browser.CallAsync(account, HttpMethod.Post, "/api/account/totp/enable", new { code = Totp.Code(key) })).Succeeded();
        // A change of the factors ends the other sessions; this one starts again.
        using var again = idp.OpenBrowser();
        var mfa = await again.SignInAsync(user, await again.OpenAsync(request.Url));
        var response = await again.SubmitAsync(mfa, "/login/mfa", ("code", Totp.Code(key)));

        var id = await idp.ValidateAsync((await request.RedeemAsync(response)).Succeeded().IdToken, client.Id, "JWT");
        Assert.Equal("mfa", id.GetClaim("acr").Value);
        Assert.Equal(["mfa", "otp", "pwd"], id.Claims.Where(c => c.Type == "amr").Select(c => c.Value).Order());
    }
}
