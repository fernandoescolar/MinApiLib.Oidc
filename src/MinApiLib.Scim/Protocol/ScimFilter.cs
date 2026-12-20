// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>A parsed SCIM filter (RFC 7644 section 3.4.2.2).</summary>
public abstract record ScimFilter
{
    public static ScimFilter Parse(string filter)
    {
        var parser = new ScimFilterParser(filter);
        var result = parser.ParseFilter();
        parser.ExpectEnd();
        return result;
    }
}

/// <summary><c>attrPath op value</c>, or <c>attrPath pr</c> (<see cref="Value"/> is null).</summary>
public sealed record ScimComparison(ScimPath Path, string Operator, JsonNode? Value) : ScimFilter
{
    private static readonly JsonSerializerOptions Readable = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public override string ToString() => Value == null ? $"{Path} {Operator}" : $"{Path} {Operator} {Value.ToJsonString(Readable)}";
}

public sealed record ScimLogical(bool And, ScimFilter Left, ScimFilter Right) : ScimFilter
{
    public override string ToString() => $"({Left} {(And ? "and" : "or")} {Right})";
}

public sealed record ScimNot(ScimFilter Inner) : ScimFilter
{
    public override string ToString() => $"not ({Inner})";
}

/// <summary><c>emails[type eq "work"]</c>: the items of a multi-valued attribute that match the filter.</summary>
public sealed record ScimValuePath(ScimPath Path, ScimFilter Filter) : ScimFilter
{
    public override string ToString() => $"{Path}[{Filter}]";
}
