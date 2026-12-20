// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>
/// A distinguished name (RFC 4514): <c>uid=alice,ou=users,dc=example,dc=com</c>. Two names are equal when they differ only
/// in case, in spaces around the separators or in how they escape a character.
/// </summary>
public sealed class DistinguishedName : IEquatable<DistinguishedName>
{
    private readonly string _normalized;
    private readonly string[] _keys;

    private DistinguishedName(IReadOnlyList<RelativeName> names)
    {
        Names = names;
        _keys = names.Select(n => n.Key).ToArray();
        _normalized = string.Join(',', _keys);
    }

    /// <summary>The parts of the name, from the entry to the root.</summary>
    public IReadOnlyList<RelativeName> Names { get; }

    /// <summary>Reads a name.</summary>
    /// <param name="text">The text.</param>
    /// <exception cref="LdapException">It is malformed.</exception>
    public static DistinguishedName Parse(string text)
        => TryParse(text, out var name) ? name : throw new LdapException(LdapResultCode.InvalidDNSyntax, $"'{text}' is not a distinguished name.");

    /// <summary>Reads a name; false when it is malformed.</summary>
    /// <param name="text">The text.</param>
    /// <param name="name">The name.</param>
    public static bool TryParse([NotNullWhen(true)] string? text, [NotNullWhen(true)] out DistinguishedName? name)
    {
        name = null;
        if (text == null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            name = new DistinguishedName([]);
            return true;
        }

        var names = new List<RelativeName>();
        var position = 0;
        while (true)
        {
            var parts = new List<KeyValuePair<string, string>>();
            char separator;
            do
            {
                if (!TryReadPart(text, ref position, out var part, out separator))
                {
                    return false;
                }

                parts.Add(part);
            }
            while (separator == '+');

            names.Add(new RelativeName(parts));
            if (separator == '\0')
            {
                name = new DistinguishedName(names);
                return true;
            }
        }
    }

    /// <summary>A value as it is written in a name, with the special characters escaped.</summary>
    /// <param name="value">The value.</param>
    public static string Escape(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var escaped = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c == '\0')
            {
                escaped.Append("\\00");
                continue;
            }

            if (c is '"' or '+' or ',' or ';' or '<' or '>' or '\\' or '='
                || (c == '#' && i == 0)
                || (c == ' ' && (i == 0 || i == value.Length - 1)))
            {
                escaped.Append('\\');
            }

            escaped.Append(c);
        }

        return escaped.ToString();
    }

    /// <summary>Whether this is that name or one under it.</summary>
    /// <param name="ancestor">The other name.</param>
    public bool IsWithin(DistinguishedName ancestor)
    {
        ArgumentNullException.ThrowIfNull(ancestor);
        return _keys.Length >= ancestor._keys.Length && _keys.AsSpan(_keys.Length - ancestor._keys.Length).SequenceEqual(ancestor._keys);
    }

    /// <summary>Whether this name is right under that one.</summary>
    /// <param name="parent">The other name.</param>
    public bool IsChildOf(DistinguishedName parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        return _keys.Length == parent._keys.Length + 1 && IsWithin(parent);
    }

    /// <inheritdoc />
    public bool Equals(DistinguishedName? other) => other != null && _normalized == other._normalized;

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as DistinguishedName);

    /// <inheritdoc />
    public override int GetHashCode() => _normalized.GetHashCode(StringComparison.Ordinal);

    /// <inheritdoc />
    public override string ToString() => string.Join(',', Names);

    // type=value, up to a separator that is not escaped.
    private static bool TryReadPart(string text, ref int position, out KeyValuePair<string, string> part, out char separator)
    {
        part = default;
        separator = '\0';
        var equals = text.IndexOf('=', position);
        if (equals < 0)
        {
            return false;
        }

        var type = text[position..equals].Trim();
        if (type.Length == 0 || !type.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.'))
        {
            return false;
        }

        position = equals + 1;
        while (position < text.Length && text[position] == ' ')
        {
            position++;
        }

        // Escapes of bytes (\C3\A1) are UTF-8, so the value is built in bytes.
        var value = new List<byte>();
        var kept = 0;
        var buffer = new byte[4];
        for (; position < text.Length; position++)
        {
            var c = text[position];
            if (c is ',' or ';' or '+')
            {
                separator = c == ';' ? ',' : c;
                position++;
                break;
            }

            if (c == '\\')
            {
                if (position + 1 >= text.Length)
                {
                    return false;
                }

                if (position + 2 < text.Length && char.IsAsciiHexDigit(text[position + 1]) && char.IsAsciiHexDigit(text[position + 2]))
                {
                    value.Add(byte.Parse(text.AsSpan(position + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    position += 2;
                }
                else
                {
                    position++;
                    value.Add((byte)text[position]);
                }

                kept = value.Count;
                continue;
            }

            if (!Rune.TryGetRuneAt(text, position, out var rune))
            {
                return false;
            }

            value.AddRange(buffer.AsSpan(0, rune.EncodeToUtf8(buffer)));
            position += rune.Utf16SequenceLength - 1;
            if (c != ' ')
            {
                kept = value.Count;
            }
        }

        if (separator != '\0' && position >= text.Length)
        {
            return false;
        }

        // The spaces at the end that are not escaped are not part of the value.
        part = new(type, Encoding.UTF8.GetString(value.ToArray(), 0, kept));
        return true;
    }
}
