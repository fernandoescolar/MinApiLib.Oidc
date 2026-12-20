// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>What a search needs of a container.</summary>
public sealed class LdapContainerQuery
{
    private readonly string _containerDn;
    private readonly string _namingAttribute;
    private readonly HashSet<string> _needed;

    internal LdapContainerQuery(string containerDn, string namingAttribute, LdapFilter filter, HashSet<string> needed)
    {
        _containerDn = containerDn;
        _namingAttribute = namingAttribute;
        Filter = filter;
        _needed = needed;
    }

    /// <summary>The filter the entries must match.</summary>
    public LdapFilter Filter { get; }

    /// <summary>The distinguished name of an entry of the container.</summary>
    /// <param name="name">The value of its naming attribute.</param>
    public string Dn(string name) => $"{_namingAttribute}={DistinguishedName.Escape(name)},{_containerDn}";

    /// <summary>
    /// Whether the search returns the attribute or looks at it. For the ones that are expensive to read; the others can always
    /// be in the entries.
    /// </summary>
    /// <param name="attribute">The name of the attribute.</param>
    public bool Needs(string attribute)
        => _needed.Contains(attribute) || _needed.Contains(LdapAttributes.IsOperational(attribute) ? "+" : "*");

    /// <summary>
    /// The values an entry must have one of to match the filter, looking only at some attributes: the ones the store can find
    /// entries by. <c>(&amp;(objectClass=person)(|(uid=a)(mail=b)))</c> with <c>uid</c> and <c>mail</c> is both of them. Null when
    /// the filter also accepts entries with none of them, so every entry is needed.
    /// </summary>
    /// <param name="attributes">The names of the attributes.</param>
    public IReadOnlyList<LdapEqualFilter>? Alternatives(params string[] attributes) => Alternatives(Filter, attributes);

    private static List<LdapEqualFilter>? Alternatives(LdapFilter filter, string[] attributes)
    {
        switch (filter)
        {
            case LdapEqualFilter equal when attributes.Contains(equal.Attribute, StringComparer.OrdinalIgnoreCase):
                return [equal];

            // Any of the conditions will do: the one that leaves fewer.
            case LdapAndFilter and:
                return and.Items.Select(item => Alternatives(item, attributes)).OfType<List<LdapEqualFilter>>().MinBy(found => found.Count);

            case LdapOrFilter or:
                var all = or.Items.Select(item => Alternatives(item, attributes)).ToList();
                return all.Contains(null) ? null : all.SelectMany(found => found!).ToList();

            default:
                return null;
        }
    }
}
