// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.JwtBearer;

/// <summary>
/// Which access tokens a JWT bearer scheme accepts.
/// </summary>
public enum DPoPTokenMode
{
    /// <summary>
    /// Bearer tokens and DPoP-bound tokens. A DPoP-bound token still needs its proof: it is rejected as a bearer token.
    /// </summary>
    Allowed,

    /// <summary>Only DPoP-bound tokens, each with its proof.</summary>
    Required
}
