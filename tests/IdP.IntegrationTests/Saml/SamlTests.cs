// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Saml;

/// <summary>Applications of SAML 2.0, from their metadata to the logout of all of them.</summary>
public sealed class SamlTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task A_user_signs_in_to_two_applications_and_one_signs_them_out_of_both(Database database)
    {
        var idp = await installations.GetAsync(database);
        using var first = await SamlClient.RegisterAsync(idp);
        using var second = await SamlClient.RegisterAsync(idp);
        var user = await (await idp.AdminAsync()).CreateUserAsync();
        using var browser = idp.OpenBrowser();

        var login = (await browser.OpenAsync(first.SignInUrl("_one", "here"))).Is("login");
        var assertion = await first.ReadAssertionAsync(await browser.SignInAsync(user, login), "_one", "here");
        var other = await second.ReadAssertionAsync(await browser.OpenAsync(second.SignInUrl("_two", "there")), "_two", "there");
        Assert.NotEqual(SamlClient.Find(assertion, "NameID").InnerText, SamlClient.Find(other, "NameID").InnerText);

        var request = await second.ReadRedirectAsync(await browser.OpenAsync(first.SignOutUrl("_out", assertion)), "SAMLRequest");
        Assert.Equal(SamlClient.Find(other, "NameID").InnerText, SamlClient.Find(request, "NameID").InnerText);
        var page = (await browser.OpenAsync(second.SignedOutUrl(request.GetAttribute("ID")))).Is("logout");
        var back = await browser.OpenAsync(page.Model.GetProperty("postLogoutRedirectUri").GetString()!);

        Assert.Equal("_out", (await first.ReadRedirectAsync(back, "SAMLResponse")).GetAttribute("InResponseTo"));
        Assert.Equal("bye", back["RelayState"]);
        (await browser.OpenAsync(first.SignInUrl("_again", "here"))).Is("login");
    }

    [Theory, EveryDatabase]
    public async Task An_application_cannot_ask_for_another(Database database)
    {
        var idp = await installations.GetAsync(database);
        using var first = await SamlClient.RegisterAsync(idp);
        using var second = await SamlClient.RegisterAsync(idp);
        using var browser = idp.OpenBrowser();

        // The message of one with the signature of the other.
        var mine = first.SignInUrl("_1", "x");
        var theirs = second.SignInUrl("_1", "x");
        var mixed = mine[..mine.IndexOf("&Signature=", StringComparison.Ordinal)] + theirs[theirs.IndexOf("&Signature=", StringComparison.Ordinal)..];

        Assert.Equal(HttpStatusCode.BadRequest, (await browser.OpenAsync(mixed)).Is("error").Status);
    }
}
