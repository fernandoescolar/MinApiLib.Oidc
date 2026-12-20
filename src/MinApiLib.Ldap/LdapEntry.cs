// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>An entry of the directory, with the attributes the search asked for.</summary>
/// <param name="Dn">Its distinguished name.</param>
/// <param name="Attributes">Its attributes.</param>
public sealed record LdapEntry(string Dn, IReadOnlyList<LdapAttribute> Attributes)
{
    /// <summary>The attribute with that name, whatever the case.</summary>
    /// <param name="name">The name.</param>
    public LdapAttribute? Find(string name) => Attributes.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The first value of an attribute as text, or null when it has none.</summary>
    /// <param name="name">The name.</param>
    public string? Text(string name) => Texts(name).FirstOrDefault();

    /// <summary>The values of an attribute as text; none when the entry does not have it.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<string> Texts(string name) => Find(name)?.Texts ?? [];
}
