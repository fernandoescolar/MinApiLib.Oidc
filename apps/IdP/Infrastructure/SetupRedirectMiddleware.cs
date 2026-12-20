// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>While there is no administrator, every page leads to the one that creates it. The APIs and the protocol endpoints go on.</summary>
public sealed class SetupRedirectMiddleware(RequestDelegate next, AdminSetup setup)
{
    public async Task InvokeAsync(HttpContext http)
    {
        if (IsPage(http.Request) && await setup.IsPendingAsync(http.RequestAborted))
        {
            http.Response.Redirect(PageRoutes.Setup);
            return;
        }

        await next(http);
    }

    // A browser that navigates asks for HTML; a client of an API does not.
    private static bool IsPage(HttpRequest request)
        => HttpMethods.IsGet(request.Method)
            && !request.Path.StartsWithSegments(PageRoutes.Setup)
            && request.GetTypedHeaders().Accept.Any(type => type.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase));
}
