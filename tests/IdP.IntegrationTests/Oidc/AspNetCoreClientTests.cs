// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>A web application and an API with the handlers of ASP.NET Core, which know nothing about this server.</summary>
public sealed class AspNetCoreClientTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task A_user_signs_in_to_the_application_and_it_calls_the_API(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync(new { firstName = "Ana", lastName = "Ruiz" });
        var api = AdminApi.NewName("api");
        await admin.PutAsync("api-scopes/" + api, new { });
        await admin.PutAsync("api-resources/" + api, new { scopes = new[] { api } });
        await using var app = new WebClient();
        await app.StartAsync();
        var client = await admin.CreateClientAsync(["authorization_code"], new { redirectUris = new[] { app.Address + "signin-oidc" }, allowedScopes = new[] { "openid", "profile", api } });
        app.Configure(idp, client, api);
        using var browser = idp.OpenBrowser();

        var page = await browser.SignInAsync(user, await browser.OpenAsync(app.Address.ToString()));

        Assert.Equal(app.Address, page.Url);
        Assert.Equal($"Ana Ruiz, API: {user.Id}", page.Html);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.OpenAsync(app.Address + "api")).Status);
    }
}
