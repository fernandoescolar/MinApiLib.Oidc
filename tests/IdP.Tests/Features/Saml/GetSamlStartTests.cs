// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class GetSamlStartTests(IdPFixture fixture)
{
    [Fact]
    public async Task Signs_in_without_a_request_when_the_application_accepts_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin, saml =>
        {
            saml["allowIdPInitiated"] = true;
            saml["defaultRelayState"] = "/home";
        });

        // What comes in the query is not for the application: anybody can write it.
        var response = await SamlApp.FollowAsync(admin, await admin.Get($"/saml/start/{app.ClientId}?RelayState=https://evil.example.com"));

        var (url, xml, relayState) = await SamlApp.PostedAsync(response);
        Assert.Equal(app.Acs, url);
        Assert.Equal("/home", relayState);
        Assert.False(xml.HasAttribute("InResponseTo"));
        await SamlApp.AssertionAsync(admin, response);
    }

    [Fact]
    public async Task Shows_the_error_page_when_the_application_does_not_accept_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);

        await SamlApp.AssertErrorPageAsync(await admin.Get($"/saml/start/{app.ClientId}"), "starts in the application");
        await SamlApp.AssertErrorPageAsync(await admin.Get("/saml/start/unknown"), "not registered");
    }
}
