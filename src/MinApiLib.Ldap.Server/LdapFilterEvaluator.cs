// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>
/// Checks a filter on an entry. The logic has three values, as in RFC 4511: null is unknown, and the negation of unknown is
/// unknown.
/// </summary>
internal static class LdapFilterEvaluator
{
    /// <summary>The rule of Active Directory that follows nested groups. Here there are none, so it is an equality.</summary>
    private const string InChain = "1.2.840.113556.1.4.1941";

    public static bool Matches(LdapFilter filter, LdapEntry entry)
        => Evaluate(filter, name => entry.Find(name)?.Values ?? [], entry.Dn) == true;

    /// <summary>Whether entries with those classes could match, whatever their other attributes are.</summary>
    public static bool CouldMatch(LdapFilter filter, IReadOnlyList<string> objectClasses)
    {
        var classes = objectClasses.Select(c => (ReadOnlyMemory<byte>)Encoding.UTF8.GetBytes(c)).ToList();
        return Evaluate(filter, name => name.Equals("objectClass", StringComparison.OrdinalIgnoreCase) ? classes : null, null) != false;
    }

    public static string? AttributeOf(LdapFilter filter) => filter switch
    {
        LdapPresentFilter f => f.Attribute,
        LdapEqualFilter f => f.Attribute,
        LdapApproximateFilter f => f.Attribute,
        LdapGreaterOrEqualFilter f => f.Attribute,
        LdapLessOrEqualFilter f => f.Attribute,
        LdapSubstringsFilter f => f.Attribute,
        LdapExtensibleFilter f => f.Attribute,
        _ => null
    };

    private static bool? Evaluate(LdapFilter filter, Func<string, IReadOnlyList<ReadOnlyMemory<byte>>?> values, string? dn)
    {
        switch (filter)
        {
            case LdapAndFilter and:
                var all = and.Items.Select(item => Evaluate(item, values, dn)).ToList();
                return all.Contains(false) ? false : all.Contains(null) ? null : true;
            case LdapOrFilter or:
                var any = or.Items.Select(item => Evaluate(item, values, dn)).ToList();
                return any.Contains(true) ? true : any.Contains(null) ? null : false;
            case LdapNotFilter not:
                return !Evaluate(not.Item, values, dn);
            case LdapExtensibleFilter extensible:
                return EvaluateExtensible(extensible, values, dn);
        }

        var name = AttributeOf(filter)!;
        if (values(name) is not { } found)
        {
            return null;
        }

        return filter switch
        {
            LdapPresentFilter => found.Count > 0,
            LdapEqualFilter equal => AnyEqual(name, found, equal.Value),
            LdapApproximateFilter approximate => AnyEqual(name, found, approximate.Value),
            LdapGreaterOrEqualFilter greater => found.Any(v => Compare(v, greater.Value) >= 0),
            LdapLessOrEqualFilter less => found.Any(v => Compare(v, less.Value) <= 0),
            LdapSubstringsFilter substrings => found.Any(v => MatchesParts(v, substrings)),
            _ => null
        };
    }

    private static bool? EvaluateExtensible(LdapExtensibleFilter filter, Func<string, IReadOnlyList<ReadOnlyMemory<byte>>?> values, string? dn)
    {
        if (filter.Attribute is not { } name || filter.MatchingRule is not (null or InChain or "caseIgnoreMatch" or "2.5.13.2" or "distinguishedNameMatch" or "2.5.13.1"))
        {
            return null;
        }

        if (values(name) is not { } found)
        {
            return null;
        }

        return AnyEqual(name, found, filter.Value)
            || (filter.DnAttributes && DistinguishedName.TryParse(dn, out var parsed)
                && parsed.Names.SelectMany(n => n.Parts).Any(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase) && Normalize(p.Value) == Normalize(filter.Value)));
    }

    private static bool AnyEqual(string name, IReadOnlyList<ReadOnlyMemory<byte>> found, ReadOnlyMemory<byte> value)
    {
        if (LdapAttributes.IsName(name))
        {
            return DistinguishedName.TryParse(Encoding.UTF8.GetString(value.Span), out var wanted)
                && found.Any(v => DistinguishedName.TryParse(Encoding.UTF8.GetString(v.Span), out var dn) && dn.Equals(wanted));
        }

        var normalized = Normalize(value);
        return found.Any(v => Normalize(v) == normalized);
    }

    private static int Compare(ReadOnlyMemory<byte> one, ReadOnlyMemory<byte> other)
    {
        var (a, b) = (Normalize(one), Normalize(other));
        return long.TryParse(a, out var x) && long.TryParse(b, out var y) ? x.CompareTo(y) : string.CompareOrdinal(a, b);
    }

    private static bool MatchesParts(ReadOnlyMemory<byte> value, LdapSubstringsFilter filter)
    {
        var text = Normalize(value);
        var position = 0;
        if (filter.Initial is { } initial)
        {
            var start = Fold(initial);
            if (!text.StartsWith(start, StringComparison.Ordinal))
            {
                return false;
            }

            position = start.Length;
        }

        foreach (var part in filter.Middle)
        {
            var middle = Fold(part);
            var found = text.IndexOf(middle, position, StringComparison.Ordinal);
            if (found < 0)
            {
                return false;
            }

            position = found + middle.Length;
        }

        return filter.Final is not { } final || text.AsSpan(position).EndsWith(Fold(final), StringComparison.Ordinal);
    }

    // Case and repeated spaces do not matter, as in caseIgnoreMatch.
    private static string Normalize(ReadOnlyMemory<byte> value) => Normalize(Encoding.UTF8.GetString(value.Span));

    private static string Normalize(string value) => Fold(value).Trim();

    private static string Fold(ReadOnlyMemory<byte> value) => Fold(Encoding.UTF8.GetString(value.Span));

    private static string Fold(string value)
    {
        var folded = value.ToUpperInvariant();
        while (folded.Contains("  ", StringComparison.Ordinal))
        {
            folded = folded.Replace("  ", " ", StringComparison.Ordinal);
        }

        return folded;
    }
}
