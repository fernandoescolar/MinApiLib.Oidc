// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>Answers the page that posts a message to an application.</summary>
public sealed class SamlPostResult(SamlPostPage page) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.Headers.ContentSecurityPolicy = SamlPostPage.ContentSecurityPolicy;
        httpContext.Response.Headers.CacheControl = "no-store";
        httpContext.Response.ContentType = "text/html; charset=utf-8";
        return httpContext.Response.WriteAsync(page.Html, httpContext.RequestAborted);
    }
}
