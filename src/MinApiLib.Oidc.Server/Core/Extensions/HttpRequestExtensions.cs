// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Extensions;

public static class HttpRequestExtensions
{
    public static string? GetCorsOrigin(this HttpRequest request)
    {
        var origin = request.Headers["Origin"].FirstOrDefault();
        var thisOrigin = request.Scheme + "://" + request.Host;

        if (origin != null && origin != thisOrigin)
        {
            return origin;
        }

        return null;
    }

    internal static bool HasApplicationFormContentType(this HttpRequest request)
    {
        if (request.ContentType is null) return false;

        if (MediaTypeHeaderValue.TryParse(request.ContentType, out var header))
        {
            return header.MediaType.Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    /// <summary>The parameters of the request's form. Check the content type first.</summary>
    internal static async Task<NameValueCollection> ReadFormParametersAsync(this HttpRequest request, CancellationToken cancellationToken)
        => (await request.ReadFormAsync(cancellationToken)).AsNameValueCollection();

    /// <summary>The parameters of the request's form, or <c>null</c> when the request is not form-encoded.</summary>
    internal static async Task<NameValueCollection?> TryReadFormParametersAsync(this HttpRequest request, CancellationToken cancellationToken)
        => request.HasApplicationFormContentType() ? await request.ReadFormParametersAsync(cancellationToken) : null;

    /// <summary>
    /// The protocol parameters of an endpoint that takes both GET and POST: the query of a GET, the form of a POST,
    /// or <c>null</c> when a POST is not form-encoded.
    /// </summary>
    internal static Task<NameValueCollection?> ReadQueryOrFormParametersAsync(this HttpRequest request, CancellationToken cancellationToken)
        => HttpMethods.IsGet(request.Method)
            ? Task.FromResult<NameValueCollection?>(request.Query.AsNameValueCollection())
            : request.TryReadFormParametersAsync(cancellationToken);
}
