// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>Who a connection is authenticated as.</summary>
/// <param name="Dn">The distinguished name.</param>
/// <param name="OnlyOwnEntry">Whether it sees its own entry and nothing else, for users. Applications see everything.</param>
public sealed record LdapIdentity(string Dn, bool OnlyOwnEntry = false);
