// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

[assembly: AssemblyFixture(typeof(IdP.Tests.IdPFixture))]

namespace IdP.Tests;

/// <summary>Signs users in through the login page, as a browser would.</summary>
public static class Browser
{
    public static async Task<HttpResponseMessage> SignInAsync(HttpClient browser, string userName, string password, string? returnUrl = null)
    {
        var loginUrl = returnUrl == null ? "/login" : "/login?returnUrl=" + Uri.EscapeDataString(returnUrl);
        var page = await browser.Get(loginUrl);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var (appId, model) = await Pages.ReadAsync(page);
        Assert.Equal("login", appId);
        var (fieldName, _, token) = Pages.Antiforgery(model);

        return await browser.PostForm("/login", new Dictionary<string, string>
        {
            [fieldName] = token,
            ["username"] = userName,
            ["password"] = password,
            ["returnUrl"] = returnUrl ?? string.Empty
        });
    }

    /// <summary>A signed-in administrator, with the antiforgery header the APIs need.</summary>
    public static async Task<HttpClient> AdminAsync(IdPFixture fixture)
    {
        var browser = fixture.CreateBrowser();
        var response = await SignInAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await AddAntiforgeryHeaderAsync(browser, "/admin");
        return browser;
    }

    public static async Task AddAntiforgeryHeaderAsync(HttpClient browser, string consolePath)
    {
        var console = await browser.Get(consolePath);
        Assert.Equal(HttpStatusCode.OK, console.StatusCode);
        var (_, model) = await Pages.ReadAsync(console);
        var (_, headerName, token) = Pages.Antiforgery(model);
        browser.DefaultRequestHeaders.Remove(headerName);
        browser.DefaultRequestHeaders.Add(headerName, token);
    }
}
