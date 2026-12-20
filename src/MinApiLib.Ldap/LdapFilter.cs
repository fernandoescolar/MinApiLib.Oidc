// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>
/// What the entries of a search must match (RFC 4515): <c>(&amp;(objectClass=person)(uid=alice))</c>. Build it with
/// <see cref="Parse"/> or with its nodes. Never put a value in the text without <see cref="Escape(string)"/>: the nodes do not
/// need it.
/// </summary>
public abstract record LdapFilter
{
    private const int MaxDepth = 50;

    private protected LdapFilter()
    {
    }

    /// <summary>Every entry: they all have an <c>objectClass</c>.</summary>
    public static LdapFilter Any { get; } = new LdapPresentFilter("objectClass");

    /// <summary>Reads a filter.</summary>
    /// <param name="text">The text.</param>
    /// <exception cref="FormatException">It is malformed.</exception>
    public static LdapFilter Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var trimmed = text.Trim();
        var position = 0;
        var filter = ParseNode(trimmed, ref position, 0);
        return position == trimmed.Length ? filter : throw Invalid(trimmed, position);
    }

    /// <summary>A value as it is written in a filter, with the special characters escaped.</summary>
    /// <param name="value">The value.</param>
    public static string Escape(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Escape(Encoding.UTF8.GetBytes(value));
    }

    /// <summary>A binary value as it is written in a filter.</summary>
    /// <param name="value">The value.</param>
    public static string Escape(ReadOnlySpan<byte> value)
    {
        var escaped = new StringBuilder(value.Length);
        while (!value.IsEmpty)
        {
            var status = Rune.DecodeFromUtf8(value, out var rune, out var length);
            if (status != OperationStatus.Done || rune.Value is 0 or '*' or '(' or ')' or '\\')
            {
                foreach (var b in value[..length])
                {
                    escaped.Append('\\').Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }
            }
            else
            {
                escaped.Append(rune);
            }

            value = value[length..];
        }

        return escaped.ToString();
    }

    /// <inheritdoc />
    public sealed override string ToString()
    {
        var text = new StringBuilder();
        Write(text);
        return text.ToString();
    }

    internal abstract void Write(StringBuilder text);

    private static LdapFilter ParseNode(string text, ref int position, int depth)
    {
        if (depth > MaxDepth)
        {
            throw new FormatException("The filter has too many levels.");
        }

        Expect(text, ref position, '(');
        var kind = position < text.Length ? text[position] : '\0';
        LdapFilter filter;
        switch (kind)
        {
            case '&' or '|':
                position++;
                var items = new List<LdapFilter>();
                while (position < text.Length && text[position] == '(')
                {
                    items.Add(ParseNode(text, ref position, depth + 1));
                }

                filter = kind == '&' ? new LdapAndFilter(items) : new LdapOrFilter(items);
                break;

            case '!':
                position++;
                filter = new LdapNotFilter(ParseNode(text, ref position, depth + 1));
                break;

            default:
                filter = ParseItem(text, ref position);
                break;
        }

        Expect(text, ref position, ')');
        return filter;
    }

    private static LdapFilter ParseItem(string text, ref int position)
    {
        var start = position;
        var end = text.IndexOf(')', start);
        var equals = text.IndexOf('=', start);
        if (end < 0 || equals < 0 || equals > end)
        {
            throw Invalid(text, start);
        }

        position = end;
        var value = text[(equals + 1)..end];
        var left = text[start..equals];
        if (left.EndsWith(':'))
        {
            return ParseExtensible(left[..^1], value, text, start);
        }

        var type = left.TrimEnd('>', '<', '~');
        if (type.Length == 0 || left.Length - type.Length > 1 || !type.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or ';' or '.'))
        {
            throw Invalid(text, start);
        }

        return left[^1] switch
        {
            '>' => new LdapGreaterOrEqualFilter(type, Unescape(value)),
            '<' => new LdapLessOrEqualFilter(type, Unescape(value)),
            '~' => new LdapApproximateFilter(type, Unescape(value)),
            _ when value == "*" => new LdapPresentFilter(type),
            _ when value.Contains('*') => ParseSubstrings(type, value.Split('*')),
            _ => new LdapEqualFilter(type, Unescape(value))
        };
    }

    private static LdapSubstringsFilter ParseSubstrings(string type, string[] parts)
        => new(
            type,
            parts[0].Length == 0 ? (ReadOnlyMemory<byte>?)null : Unescape(parts[0]),
            parts[1..^1].Where(p => p.Length > 0).Select(Unescape).ToList(),
            parts[^1].Length == 0 ? (ReadOnlyMemory<byte>?)null : Unescape(parts[^1]));

    // type[:dn][:rule]:=value
    private static LdapExtensibleFilter ParseExtensible(string left, string value, string text, int position)
    {
        var parts = left.Split(':').ToList();
        var dn = parts.Skip(1).Any(p => p.Equals("dn", StringComparison.OrdinalIgnoreCase));
        var rule = parts.Skip(1).FirstOrDefault(p => !p.Equals("dn", StringComparison.OrdinalIgnoreCase));
        if (parts.Count > 3 || (parts[0].Length == 0 && string.IsNullOrEmpty(rule)))
        {
            throw Invalid(text, position);
        }

        return new LdapExtensibleFilter(rule, parts[0].Length == 0 ? null : parts[0], Unescape(value), dn);
    }

    private static ReadOnlyMemory<byte> Unescape(string value)
    {
        if (!value.Contains('\\'))
        {
            return Encoding.UTF8.GetBytes(value);
        }

        var bytes = new ArrayBufferWriter<byte>(value.Length);
        for (var i = 0; i < value.Length;)
        {
            if (value[i] == '\\')
            {
                if (i + 2 >= value.Length || !byte.TryParse(value.AsSpan(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var b))
                {
                    throw new FormatException("A backslash in a filter goes before two hexadecimal digits.");
                }

                bytes.Write([b]);
                i += 3;
                continue;
            }

            var next = value.IndexOf('\\', i);
            next = next < 0 ? value.Length : next;
            bytes.Write(Encoding.UTF8.GetBytes(value[i..next]));
            i = next;
        }

        return bytes.WrittenMemory;
    }

    private static void Expect(string text, ref int position, char expected)
    {
        if (position >= text.Length || text[position] != expected)
        {
            throw Invalid(text, position);
        }

        position++;
    }

    private static FormatException Invalid(string text, int position) => new($"'{text}' is not an LDAP filter: see position {position}.");
}

/// <summary>Entries that match all of them; every entry when there is none.</summary>
/// <param name="Items">The filters.</param>
public sealed record LdapAndFilter(IReadOnlyList<LdapFilter> Items) : LdapFilter
{
    internal override void Write(StringBuilder text)
    {
        text.Append("(&");
        foreach (var item in Items)
        {
            item.Write(text);
        }

        text.Append(')');
    }
}

/// <summary>Entries that match one of them; no entry when there is none.</summary>
/// <param name="Items">The filters.</param>
public sealed record LdapOrFilter(IReadOnlyList<LdapFilter> Items) : LdapFilter
{
    internal override void Write(StringBuilder text)
    {
        text.Append("(|");
        foreach (var item in Items)
        {
            item.Write(text);
        }

        text.Append(')');
    }
}

/// <summary>Entries that do not match it.</summary>
/// <param name="Item">The filter.</param>
public sealed record LdapNotFilter(LdapFilter Item) : LdapFilter
{
    internal override void Write(StringBuilder text)
    {
        text.Append("(!");
        Item.Write(text);
        text.Append(')');
    }
}

/// <summary>Entries with that attribute.</summary>
/// <param name="Attribute">The name of the attribute.</param>
public sealed record LdapPresentFilter(string Attribute) : LdapFilter
{
    internal override void Write(StringBuilder text) => text.Append('(').Append(Attribute).Append("=*)");
}

/// <summary>Entries with that value.</summary>
/// <param name="Attribute">The name of the attribute.</param>
/// <param name="Value">The value.</param>
public sealed record LdapEqualFilter(string Attribute, ReadOnlyMemory<byte> Value) : LdapFilter
{
    /// <summary>Compares with a text, which needs no escapes here.</summary>
    /// <param name="attribute">The name of the attribute.</param>
    /// <param name="value">The value.</param>
    public LdapEqualFilter(string attribute, string value)
        : this(attribute, Encoding.UTF8.GetBytes(value))
    {
    }

    internal override void Write(StringBuilder text) => text.Append('(').Append(Attribute).Append('=').Append(Escape(Value.Span)).Append(')');
}

/// <summary>Entries with a value after that one, or equal.</summary>
/// <param name="Attribute">The name of the attribute.</param>
/// <param name="Value">The value.</param>
public sealed record LdapGreaterOrEqualFilter(string Attribute, ReadOnlyMemory<byte> Value) : LdapFilter
{
    internal override void Write(StringBuilder text) => text.Append('(').Append(Attribute).Append(">=").Append(Escape(Value.Span)).Append(')');
}

/// <summary>Entries with a value before that one, or equal.</summary>
/// <param name="Attribute">The name of the attribute.</param>
/// <param name="Value">The value.</param>
public sealed record LdapLessOrEqualFilter(string Attribute, ReadOnlyMemory<byte> Value) : LdapFilter
{
    internal override void Write(StringBuilder text) => text.Append('(').Append(Attribute).Append("<=").Append(Escape(Value.Span)).Append(')');
}

/// <summary>Entries with a value like that one, as the server understands it.</summary>
/// <param name="Attribute">The name of the attribute.</param>
/// <param name="Value">The value.</param>
public sealed record LdapApproximateFilter(string Attribute, ReadOnlyMemory<byte> Value) : LdapFilter
{
    internal override void Write(StringBuilder text) => text.Append('(').Append(Attribute).Append("~=").Append(Escape(Value.Span)).Append(')');
}

/// <summary>Entries with a value that starts, contains in that order, and ends with those parts.</summary>
/// <param name="Attribute">The name of the attribute.</param>
/// <param name="Initial">The start, or null.</param>
/// <param name="Middle">The parts in between.</param>
/// <param name="Final">The end, or null.</param>
public sealed record LdapSubstringsFilter(string Attribute, ReadOnlyMemory<byte>? Initial, IReadOnlyList<ReadOnlyMemory<byte>> Middle, ReadOnlyMemory<byte>? Final) : LdapFilter
{
    internal override void Write(StringBuilder text)
    {
        text.Append('(').Append(Attribute).Append('=');
        if (Initial is { } initial)
        {
            text.Append(Escape(initial.Span));
        }

        text.Append('*');
        foreach (var part in Middle)
        {
            text.Append(Escape(part.Span)).Append('*');
        }

        if (Final is { } final)
        {
            text.Append(Escape(final.Span));
        }

        text.Append(')');
    }
}

/// <summary>Entries that match with a rule of the server, such as the nested groups of Active Directory.</summary>
/// <param name="MatchingRule">The rule, or null for the one of the attribute.</param>
/// <param name="Attribute">The name of the attribute, or null for every one the rule applies to.</param>
/// <param name="Value">The value.</param>
/// <param name="DnAttributes">Whether it also looks at the values in the distinguished name.</param>
public sealed record LdapExtensibleFilter(string? MatchingRule, string? Attribute, ReadOnlyMemory<byte> Value, bool DnAttributes) : LdapFilter
{
    internal override void Write(StringBuilder text)
    {
        text.Append('(').Append(Attribute);
        if (DnAttributes)
        {
            text.Append(":dn");
        }

        if (MatchingRule != null)
        {
            text.Append(':').Append(MatchingRule);
        }

        text.Append(":=").Append(Escape(Value.Span)).Append(')');
    }
}
