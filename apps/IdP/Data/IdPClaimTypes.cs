// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>Claim types of this server that the OpenID Connect constants don't define.</summary>
public static class IdPClaimTypes
{
    /// <summary>The names of the user's groups, in tokens and in the <c>roles</c> identity resource.</summary>
    public const string Groups = "groups";
}
