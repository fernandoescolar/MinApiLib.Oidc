// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Protocol;

/// <summary>The browser of a user: keeps cookies, follows redirects and posts the forms of the pages.</summary>
public sealed class Browser : IDisposable
{
    private const int MaxRedirects = 15;

    private readonly HttpClient _http;

    public Browser(Uri address)
    {
        Address = address;
        _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = Cookies });
        _http.DefaultRequestHeaders.Accept.ParseAdd("text/html");
    }

    /// <summary>The installation it visits. After an upgrade, the same browser goes to the new one.</summary>
    public Uri Address { get; set; }

    public CookieContainer Cookies { get; } = new();

    public async Task<BrowserPage> OpenAsync(string url)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Address, url));
        return await FollowAsync(request);
    }

    /// <summary>Posts the form of a page, with its antiforgery token.</summary>
    public async Task<BrowserPage> SubmitAsync(BrowserPage page, string path, params (string Name, string Value)[] fields)
    {
        var antiforgery = page.Model.GetProperty("antiforgery");
        var form = fields.Select(f => KeyValuePair.Create(f.Name, f.Value)).Append(new(antiforgery.GetProperty("fieldName").GetString()!, antiforgery.GetProperty("token").GetString()!));
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Address, path)) { Content = new FormUrlEncodedContent(form) };
        return await FollowAsync(request);
    }

    /// <summary>Signs in at the login page, and goes on to where the page leads.</summary>
    public async Task<BrowserPage> SignInAsync(TestUser user, BrowserPage? login = null)
    {
        login ??= await OpenAsync("/login");
        login.Is("login");
        return await SubmitAsync(login, "/login", ("username", user.UserName), ("password", user.Password), ("returnUrl", login["returnUrl"] ?? string.Empty));
    }

    /// <summary>Calls a JSON API of the console the page belongs to.</summary>
    public async Task<OAuthResponse> CallAsync(BrowserPage console, HttpMethod method, string path, object? body = null)
    {
        var antiforgery = console.Model.GetProperty("antiforgery");
        using var request = new HttpRequestMessage(method, new Uri(Address, path)) { Content = body == null ? null : JsonContent.Create(body) };
        request.Headers.Add(antiforgery.GetProperty("headerName").GetString()!, antiforgery.GetProperty("token").GetString()!);
        using var response = await _http.SendAsync(request, TestContext.Current.CancellationToken);
        return await OAuthResponse.ReadAsync(response);
    }

    public void Dispose() => _http.Dispose();

    private async Task<BrowserPage> FollowAsync(HttpRequestMessage first)
    {
        var url = first.RequestUri!;
        var response = await _http.SendAsync(first, TestContext.Current.CancellationToken);
        for (var i = 0; i < MaxRedirects; i++)
        {
            using (response)
            {
                if (response.Headers.Location is not { } location)
                {
                    return new(url, response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
                }

                url = new Uri(url, location);
                if (!url.IsLoopback)
                {
                    return new(url, response.StatusCode, string.Empty);
                }
            }

            response = await _http.GetAsync(url, TestContext.Current.CancellationToken);
        }

        response.Dispose();
        throw new InvalidOperationException($"Too many redirects, the last one to {url}");
    }
}
