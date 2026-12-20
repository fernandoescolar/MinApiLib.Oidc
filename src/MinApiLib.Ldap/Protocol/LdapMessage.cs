// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Protocol;

/// <summary>A message of the protocol.</summary>
/// <param name="Id">The number of the request, which its responses repeat.</param>
/// <param name="Operation">The operation.</param>
/// <param name="Controls">The extensions.</param>
public sealed record LdapMessage(int Id, LdapOperation Operation, IReadOnlyList<LdapControl> Controls)
{
    /// <summary>A message without extensions.</summary>
    /// <param name="id">The number of the request.</param>
    /// <param name="operation">The operation.</param>
    public LdapMessage(int id, LdapOperation operation)
        : this(id, operation, [])
    {
    }
}
