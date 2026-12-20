// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Abstractions;

/// <summary>
/// Authenticates the requests of the provisioning systems. Entra ID and Okta send a static bearer token, so most hosts
/// keep hashed tokens and look them up here; an OAuth 2.0 access token works as well.
/// </summary>
public interface IScimAuthenticator
{
    /// <summary>The principal of the request, or null to answer 401. It becomes <c>HttpContext.User</c> for the providers.</summary>
    Task<ClaimsPrincipal?> AuthenticateAsync(HttpContext http);
}
