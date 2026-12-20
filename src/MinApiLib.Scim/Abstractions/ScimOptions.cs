// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Abstractions;

/// <summary>The options of the SCIM endpoints.</summary>
public sealed class ScimOptions
{
    /// <summary>The most resources a list returns, whatever <c>count</c> asks for; announced in <c>ServiceProviderConfig</c>. 200 by default.</summary>
    public int MaxResults { get; set; } = 200;

    /// <summary>How many resources a list returns when <c>count</c> is absent. 100 by default.</summary>
    public int DefaultCount { get; set; } = 100;

    /// <summary>
    /// The public URL of the endpoints, used in <c>meta.location</c> and <c>$ref</c>. By default it comes from the
    /// request (<c>scheme://host/pathBase/scim/v2</c>); set it behind a reverse proxy, or take it from the issuer of
    /// an OpenID Connect server.
    /// </summary>
    public Func<HttpContext, ValueTask<string>>? BaseUrl { get; set; }

    /// <summary>The <c>documentationUri</c> of <c>ServiceProviderConfig</c>.</summary>
    public string? DocumentationUri { get; set; }

    /// <summary>The description of the authentication scheme in <c>ServiceProviderConfig</c>.</summary>
    public string AuthenticationDescription { get; set; } = "A bearer token issued by the service provider.";

    /// <summary>Changes <c>ServiceProviderConfig</c> after it is built.</summary>
    public Action<JsonObject>? ConfigureServiceProviderConfig { get; set; }

    /// <summary>
    /// The schemas <c>/Schemas</c> lists, built from the base URL: the core User, the enterprise User extension and
    /// the core Group by default (<see cref="ScimSchemas"/>). Add or replace to describe other attributes.
    /// </summary>
    public IList<Func<string, JsonObject>> Schemas { get; } = [ScimSchemas.User, ScimSchemas.EnterpriseUser, ScimSchemas.Group];

    /// <summary>The resource types <c>/ResourceTypes</c> lists: User and Group by default.</summary>
    public IList<Func<string, JsonObject>> ResourceTypes { get; } = [ScimSchemas.UserResourceType, ScimSchemas.GroupResourceType];

    /// <summary>The base URL for a request.</summary>
    public async ValueTask<string> GetBaseUrlAsync(HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);
        if (BaseUrl != null)
        {
            return (await BaseUrl(http)).TrimEnd('/');
        }

        var request = http.Request;
        return $"{request.Scheme}://{request.Host}{request.PathBase}{ScimConstants.Path}";
    }

    /// <summary>The paging of a list: <c>startIndex</c> is 1-based and <c>count</c> is capped.</summary>
    public (int StartIndex, int Count) Paging(int? startIndex, int? count)
        => (Math.Max(startIndex ?? 1, 1), Math.Clamp(count ?? DefaultCount, 0, MaxResults));
}
