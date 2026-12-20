// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Protocol;

/// <summary>The writes, and the comparison: the value is the tag of the request, and the next one is the tag of its response.</summary>
public enum LdapUpdateKind
{
    /// <summary>Changes an entry.</summary>
    Modify = 6,
    /// <summary>Creates an entry.</summary>
    Add = 8,
    /// <summary>Deletes an entry.</summary>
    Delete = 10,
    /// <summary>Renames or moves an entry.</summary>
    Rename = 12,
    /// <summary>Compares a value.</summary>
    Compare = 14
}
