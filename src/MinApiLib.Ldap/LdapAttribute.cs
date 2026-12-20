// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>An attribute of an entry.</summary>
/// <param name="Name">The name, with its options when it has them (<c>userCertificate;binary</c>).</param>
/// <param name="Values">The values, in bytes: text is UTF-8.</param>
[SuppressMessage("Naming", "CA1711", Justification = "It is what LDAP calls it.")]
public sealed record LdapAttribute(string Name, IReadOnlyList<ReadOnlyMemory<byte>> Values)
{
    /// <summary>An attribute with text values.</summary>
    /// <param name="name">The name.</param>
    /// <param name="values">The values.</param>
    public LdapAttribute(string name, params IEnumerable<string> values)
        : this(name, values.Select(v => (ReadOnlyMemory<byte>)Encoding.UTF8.GetBytes(v)).ToList())
    {
    }

    /// <summary>The values as text.</summary>
    public IEnumerable<string> Texts => Values.Select(v => Encoding.UTF8.GetString(v.Span));
}
