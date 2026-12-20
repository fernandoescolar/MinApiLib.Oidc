// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>One level of a distinguished name: <c>uid=alice</c>, or several values (<c>cn=Alice+ou=Sales</c>).</summary>
public sealed class RelativeName
{
    internal RelativeName(IReadOnlyList<KeyValuePair<string, string>> parts)
    {
        Parts = parts;
        Key = string.Join('+', parts.Select(p => $"{p.Key.ToUpperInvariant()}={DistinguishedName.Escape(p.Value.ToUpperInvariant())}").Order(StringComparer.Ordinal));
    }

    /// <summary>The types and their values, without escapes.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Parts { get; }

    /// <summary>The type of the first value (<c>uid</c>).</summary>
    public string Type => Parts[0].Key;

    /// <summary>The first value, without escapes.</summary>
    public string Value => Parts[0].Value;

    internal string Key { get; }

    /// <inheritdoc />
    public override string ToString() => string.Join('+', Parts.Select(p => $"{p.Key}={DistinguishedName.Escape(p.Value)}"));
}
