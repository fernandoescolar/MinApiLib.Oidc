// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Abstractions;

/// <summary>What a request is to the store: the host, the public base URL of the SCIM endpoints and the options.</summary>
/// <param name="Http">The request. <c>Http.User</c> is the principal the <see cref="IScimAuthenticator"/> returned.</param>
/// <param name="BaseUrl">The public URL of the endpoints, for <c>meta.location</c> and <c>$ref</c>: <c>https://login.example.com/scim/v2</c>.</param>
/// <param name="Options">The options of the host.</param>
public sealed record ScimContext(HttpContext Http, string BaseUrl, ScimOptions Options)
{
    /// <summary>The location of a resource: <c>{BaseUrl}/Users/{id}</c>.</summary>
    public string Location(string endpoint, string id) => $"{BaseUrl}{endpoint}/{id}";

    /// <summary>The location of a user.</summary>
    public string UserLocation(string id) => Location(ScimConstants.UsersEndpoint, id);

    /// <summary>The location of a group.</summary>
    public string GroupLocation(string id) => Location(ScimConstants.GroupsEndpoint, id);

    internal static async Task<ScimContext> CreateAsync(HttpContext http)
    {
        var options = http.RequestServices.GetRequiredService<IOptions<ScimOptions>>().Value;
        return new ScimContext(http, await options.GetBaseUrlAsync(http), options);
    }
}
