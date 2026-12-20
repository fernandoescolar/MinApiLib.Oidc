// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Protocol;

/// <summary>An application registered in an installation.</summary>
public sealed record OidcClient(IdPInstallation IdP, string Id, string? Secret)
{
    /// <summary>Nobody serves it: the browser stops there, and the tests read the response.</summary>
    public const string RedirectUri = "https://app.example.test/callback";

    public AuthorizationRequest Request(string scope, params (string Name, string? Value)[] changes) => new(this, scope, changes);

    /// <summary>Asks the token endpoint, with the secret in the form when the client has one.</summary>
    public Task<OAuthResponse> TokenAsync(string grantType, params (string Name, string Value)[] parameters) => PostAsync("/connect/token", [("grant_type", grantType), .. parameters]);

    public Task<OAuthResponse> PostAsync(string path, params (string Name, string Value)[] parameters) => PostAsync(path, [], parameters);

    public Task<OAuthResponse> PostAsync(string path, (string Name, string Value)[] headers, params (string Name, string Value)[] parameters)
    {
        var form = parameters.Select(p => KeyValuePair.Create(p.Name, p.Value)).Append(new("client_id", Id));
        return IdP.PostAsync(path, Secret == null ? form : form.Append(new("client_secret", Secret)), headers);
    }

    /// <summary>The whole code flow: the user signs in with a new browser and the client redeems the code.</summary>
    public async Task<OAuthResponse> SignInAsync(TestUser user, string scope)
    {
        using var browser = IdP.OpenBrowser();
        return await SignInAsync(browser, user, scope);
    }

    public async Task<OAuthResponse> SignInAsync(Browser browser, TestUser user, string scope)
    {
        var request = Request(scope);
        var page = await browser.OpenAsync(request.Url);
        return (await request.RedeemAsync(page.AppId == "login" ? await browser.SignInAsync(user, page) : page)).Succeeded();
    }
}
