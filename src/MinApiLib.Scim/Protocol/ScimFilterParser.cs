// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>A recursive-descent parser of the filter grammar; <c>not</c> binds tighter than <c>and</c>, which binds tighter than <c>or</c>.</summary>
internal sealed class ScimFilterParser(string text)
{
    private int _position;

    public ScimFilter ParseFilter()
    {
        var left = ParseAnd();
        while (PeekWord("or"))
        {
            ReadWord();
            left = new ScimLogical(false, left, ParseAnd());
        }

        return left;
    }

    public ScimPath ParsePath()
    {
        SkipSpaces();
        var word = ReadAttributeWord() ?? throw Error("An attribute path was expected.");
        var (schema, attribute, sub) = SplitPath(word);
        ScimFilter? valueFilter = null;
        SkipSpaces();
        if (Peek() == '[')
        {
            if (sub != null)
            {
                throw Error($"A filter cannot follow the sub-attribute {sub}.");
            }

            _position++;
            valueFilter = ParseFilter();
            SkipSpaces();
            Expect(']');
            if (Peek() == '.')
            {
                _position++;
                sub = ReadAttributeWord() ?? throw Error("A sub-attribute was expected after '.'.");
                if (sub.Contains('.', StringComparison.Ordinal) || sub.Contains(':', StringComparison.Ordinal))
                {
                    throw Error($"{sub} is not a sub-attribute name.");
                }
            }
        }

        return new ScimPath(schema, attribute, sub, valueFilter);
    }

    public void ExpectEnd()
    {
        SkipSpaces();
        if (_position < text.Length)
        {
            throw Error($"Unexpected '{text[_position..]}'.");
        }
    }

    private ScimFilter ParseAnd()
    {
        var left = ParseNot();
        while (PeekWord("and"))
        {
            ReadWord();
            left = new ScimLogical(true, left, ParseNot());
        }

        return left;
    }

    private ScimFilter ParseNot()
    {
        SkipSpaces();
        if (PeekWord("not"))
        {
            var save = _position;
            ReadWord();
            SkipSpaces();
            if (Peek() == '(')
            {
                _position++;
                var inner = ParseFilter();
                SkipSpaces();
                Expect(')');
                return new ScimNot(inner);
            }

            _position = save;
        }

        if (Peek() == '(')
        {
            _position++;
            var inner = ParseFilter();
            SkipSpaces();
            Expect(')');
            return inner;
        }

        return ParseComparison();
    }

    private ScimFilter ParseComparison()
    {
        var path = ParsePath();
        if (path.ValueFilter != null)
        {
            if (path.SubAttribute != null)
            {
                // emails[type eq "work"].value eq "x" is not in the filter grammar, but provisioning systems send it.
                SkipSpaces();
                var subOperator = ReadWord() ?? throw Error($"An operator was expected after {path}.");
                var subValue = ReadValue(subOperator);
                var outer = new ScimPath(path.Schema, path.Attribute, null, null);
                return new ScimValuePath(outer, new ScimLogical(true, path.ValueFilter, new ScimComparison(new ScimPath(null, path.SubAttribute, null, null), subOperator, subValue)));
            }

            return new ScimValuePath(new ScimPath(path.Schema, path.Attribute, null, null), path.ValueFilter);
        }

        SkipSpaces();
        var op = ReadWord() ?? throw Error($"An operator was expected after {path}.");
        var value = ReadValue(op);
        return new ScimComparison(path, op, value);
    }

    private JsonValue? ReadValue(string op)
    {
        if (!ScimOperators.All.Contains(op))
        {
            throw Error($"Unknown operator '{op}'.");
        }

        op = op.ToLowerInvariant();
        if (op == ScimOperators.Present)
        {
            return null;
        }

        SkipSpaces();
        if (Peek() == '"')
        {
            return JsonValue.Create(ReadString());
        }

        var word = ReadWord() ?? throw Error("A value was expected.");
        if (word.Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return JsonValue.Create(true);
        }

        if (word.Equals("false", StringComparison.OrdinalIgnoreCase))
        {
            return JsonValue.Create(false);
        }

        if (word.Equals("null", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (decimal.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return JsonValue.Create(number);
        }

        throw Error($"'{word}' is not a value; strings go in double quotes.");
    }

    private static (string? Schema, string Attribute, string? SubAttribute) SplitPath(string word)
    {
        string? schema = null;
        var rest = word;
        var colon = word.LastIndexOf(':');
        if (colon >= 0)
        {
            schema = word[..colon];
            rest = word[(colon + 1)..];
        }

        var parts = rest.Split('.');
        if (parts.Length > 2 || parts.Any(string.IsNullOrEmpty))
        {
            throw new ScimException(StatusCodes.Status400BadRequest, $"'{word}' is not an attribute path.", ScimTypes.InvalidPath);
        }

        return (schema, parts[0], parts.Length == 2 ? parts[1] : null);
    }

    private string ReadString()
    {
        Expect('"');
        var builder = new StringBuilder();
        while (true)
        {
            if (_position >= text.Length)
            {
                throw Error("The string is not closed.");
            }

            var c = text[_position++];
            if (c == '"')
            {
                return builder.ToString();
            }

            if (c != '\\')
            {
                builder.Append(c);
                continue;
            }

            if (_position >= text.Length)
            {
                throw Error("The string is not closed.");
            }

            var escaped = text[_position++];
            switch (escaped)
            {
                case '"': builder.Append('"'); break;
                case '\\': builder.Append('\\'); break;
                case '/': builder.Append('/'); break;
                case 'b': builder.Append('\b'); break;
                case 'f': builder.Append('\f'); break;
                case 'n': builder.Append('\n'); break;
                case 'r': builder.Append('\r'); break;
                case 't': builder.Append('\t'); break;
                case 'u':
                    if (_position + 4 > text.Length || !int.TryParse(text.AsSpan(_position, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                    {
                        throw Error("Invalid \\u escape.");
                    }

                    builder.Append((char)code);
                    _position += 4;
                    break;
                default:
                    throw Error($"Invalid escape '\\{escaped}'.");
            }
        }
    }

    /// <summary>A run of attribute path characters (letters, digits, <c>_ - . : $</c>).</summary>
    private string? ReadAttributeWord()
    {
        SkipSpaces();
        var start = _position;
        while (_position < text.Length && (char.IsLetterOrDigit(text[_position]) || text[_position] is '_' or '-' or '.' or ':' or '$'))
        {
            _position++;
        }

        return _position == start ? null : text[start.._position];
    }

    private string? ReadWord()
    {
        SkipSpaces();
        var start = _position;
        while (_position < text.Length && !char.IsWhiteSpace(text[_position]) && text[_position] is not ('(' or ')' or '[' or ']' or '"'))
        {
            _position++;
        }

        return _position == start ? null : text[start.._position];
    }

    private bool PeekWord(string word)
    {
        SkipSpaces();
        return _position + word.Length <= text.Length
            && string.Compare(text, _position, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) == 0
            && (_position + word.Length == text.Length || char.IsWhiteSpace(text[_position + word.Length]) || text[_position + word.Length] is '(' or ')' or ']');
    }

    private char? Peek() => _position < text.Length ? text[_position] : null;

    private void Expect(char c)
    {
        if (Peek() != c)
        {
            throw Error($"'{c}' was expected.");
        }

        _position++;
    }

    private void SkipSpaces()
    {
        while (_position < text.Length && char.IsWhiteSpace(text[_position]))
        {
            _position++;
        }
    }

    private ScimException Error(string message) => new(StatusCodes.Status400BadRequest, $"Invalid filter at position {_position}: {message}", ScimTypes.InvalidFilter);
}
