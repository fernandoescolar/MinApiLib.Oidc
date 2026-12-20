// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Protocol;

/// <summary>Where the browser ended: a page of a server of the tests, or the address of an application, which nobody serves.</summary>
public sealed partial record BrowserPage(Uri Url, HttpStatusCode Status, string Html)
{
    /// <summary>The React application of the page: <c>login</c>, <c>consent</c>, <c>error</c>...</summary>
    public string? AppId => AppIdPattern().Match(Html) is { Success: true } match ? match.Groups[1].Value : null;

    public JsonElement Model => JsonElement.Parse(Convert.FromBase64String(ModelPattern().Match(Html).Groups[1].Value));

    /// <summary>The parameter of an authorization response, in the query or in the fragment.</summary>
    public string? this[string name] => HttpUtility.ParseQueryString(Url.Query)[name] ?? HttpUtility.ParseQueryString(Url.Fragment.TrimStart('#'))[name];

    public BrowserPage Is(string appId)
    {
        Assert.True(AppId == appId, $"Expected the page {appId}, at {Url} ({Status}): {AppId}");
        return this;
    }

    /// <summary>Checks that the browser is back at the application.</summary>
    public BrowserPage IsApplication(string redirectUri = OidcClient.RedirectUri)
    {
        Assert.True(Url.GetLeftPart(UriPartial.Path) == redirectUri, $"Expected the application, at {Url} ({Status}): {AppId}");
        return this;
    }

    [GeneratedRegex("app-id=\"([^\"]+)\"")]
    private static partial Regex AppIdPattern();

    [GeneratedRegex("app-model=\"([^\"]*)\"")]
    private static partial Regex ModelPattern();
}
