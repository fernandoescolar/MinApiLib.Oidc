// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>An attribute path: <c>userName</c>, <c>name.givenName</c>, <c>urn:...:User:department</c>, <c>emails[type eq "work"].value</c> (RFC 7644 section 3.5.2 and 3.4.2.2).</summary>
public sealed record ScimPath(string? Schema, string Attribute, string? SubAttribute, ScimFilter? ValueFilter)
{
    public static ScimPath Parse(string path)
    {
        var parser = new ScimFilterParser(path);
        var result = parser.ParsePath();
        parser.ExpectEnd();
        return result;
    }

    /// <summary>The attribute with its sub-attribute, without schema or filter: <c>name.givenName</c>.</summary>
    public string Name => SubAttribute == null ? Attribute : Attribute + "." + SubAttribute;

    public override string ToString()
    {
        var builder = new StringBuilder();
        if (Schema != null)
        {
            builder.Append(Schema).Append(':');
        }

        builder.Append(Attribute);
        if (ValueFilter != null)
        {
            builder.Append('[').Append(ValueFilter).Append(']');
        }

        if (SubAttribute != null)
        {
            builder.Append('.').Append(SubAttribute);
        }

        return builder.ToString();
    }
}
