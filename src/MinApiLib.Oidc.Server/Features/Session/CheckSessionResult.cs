// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Session;

/// <summary>
/// The check session iframe (OpenID Connect Session Management). Its page is the embedded resource
/// <c>CheckSessionResult.html</c>; the cookie name goes into it, and the hash of its script into the
/// Content-Security-Policy header.
/// </summary>
internal class CheckSessionResult : IEndpointResult
{
    private static readonly string Template = ReadTemplate();
    private static readonly string ScriptHash = HashScript(Template);

    private static volatile Page? _cache;

    private OidcServerOptions? _options;

    public CheckSessionResult()
    {
    }

    internal CheckSessionResult(OidcServerOptions options)
    {
        _options = options;
    }

    public Task ExecuteAsync(HttpContext context)
    {
        _options ??= context.RequestServices.GetRequiredService<OidcServerOptions>();

        context.Response.AddScriptCspHeaders(_options.Csp, ScriptHash);
        return context.Response.WriteHtmlAsync(GetHtml(_options.Authentication.CheckSessionCookieName));
    }

    private static string GetHtml(string cookieName)
    {
        // The options rarely change: keep the page of the last cookie name.
        var cache = _cache;
        if (cache == null || cache.CookieName != cookieName)
        {
            cache = new Page(cookieName, Template.Replace("{cookieName}", cookieName, StringComparison.Ordinal));
            _cache = cache;
        }

        return cache.Html;
    }

    private static string ReadTemplate()
    {
        using var stream = typeof(CheckSessionResult).Assembly.GetManifestResourceStream(typeof(CheckSessionResult).FullName + ".html")
            ?? throw new InvalidOperationException("The check session page is not embedded in the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    // The CSP hash source of the page's executable script: "sha256-" and the base64 SHA-256 of its text (CSP level 2).
    private static string HashScript(string html)
    {
        const string Open = "<script>";
        var start = html.IndexOf(Open, StringComparison.Ordinal) + Open.Length;
        var end = html.IndexOf("</script>", start, StringComparison.Ordinal);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(html[start..end]));
        return "sha256-" + Convert.ToBase64String(hash);
    }

    private sealed record Page(string CookieName, string Html);
}
