// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>Which entries a search looks at.</summary>
public enum LdapScope
{
    /// <summary>The base entry only.</summary>
    BaseObject = 0,
    /// <summary>The children of the base, without the base.</summary>
    SingleLevel = 1,
    /// <summary>The base and everything under it.</summary>
    WholeSubtree = 2
}
