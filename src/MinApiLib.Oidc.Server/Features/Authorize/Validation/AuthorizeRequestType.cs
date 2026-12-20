// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Authorize;

/// <summary>
/// The kind of authorize request being validated.
/// </summary>
public enum AuthorizeRequestType
{
    /// <summary>
    /// A request to the authorize endpoint.
    /// </summary>
    Authorize,

    /// <summary>
    /// Parameters sent to the pushed authorization request endpoint (RFC 9126).
    /// </summary>
    PushedAuthorization
}
