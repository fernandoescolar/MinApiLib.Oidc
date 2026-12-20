// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>What the server knows about the attributes.</summary>
internal static class LdapAttributes
{
    /// <summary>The ones that are only returned when the search asks for them, by name or with <c>+</c>.</summary>
    private static readonly HashSet<string> Operational = new(StringComparer.OrdinalIgnoreCase)
    {
        "entryUUID", "entryDN", "createTimestamp", "modifyTimestamp", "memberOf", "subschemaSubentry"
    };

    /// <summary>The ones whose values are distinguished names.</summary>
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "member", "uniqueMember", "memberOf", "manager", "owner", "seeAlso", "secretary", "entryDN"
    };

    public static bool IsOperational(string attribute) => Operational.Contains(attribute);

    public static bool IsName(string attribute) => Names.Contains(attribute);

    /// <summary>The entry with the attributes a search asks for.</summary>
    public static LdapEntry Select(LdapEntry entry, IReadOnlyList<string> requested, bool typesOnly)
    {
        var all = requested.Count == 0 || requested.Contains("*");
        var operational = requested.Contains("+");
        var attributes = entry.Attributes
            .Where(a => a.Values.Count > 0 && (requested.Contains(a.Name, StringComparer.OrdinalIgnoreCase) || (IsOperational(a.Name) ? operational : all)));
        return entry with { Attributes = (typesOnly ? attributes.Select(a => a with { Values = [] }) : attributes).ToList() };
    }

    /// <summary>Adds the names of the attributes a filter looks at.</summary>
    public static void Collect(LdapFilter filter, HashSet<string> names)
    {
        switch (filter)
        {
            case LdapAndFilter and:
                foreach (var item in and.Items)
                {
                    Collect(item, names);
                }

                break;
            case LdapOrFilter or:
                foreach (var item in or.Items)
                {
                    Collect(item, names);
                }

                break;
            case LdapNotFilter not:
                Collect(not.Item, names);
                break;
            default:
                names.Add(LdapFilterEvaluator.AttributeOf(filter) ?? "*");
                break;
        }
    }
}
