// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>The identifier of the user for an application.</summary>
/// <param name="Value">The identifier.</param>
/// <param name="Format">One of <see cref="SamlConstants.NameIdFormats"/>.</param>
public sealed record SamlNameId(string Value, string? Format = null)
{
    internal static SamlNameId Read(XmlElement element) => new(element.InnerText.Trim(), element.Attribute("Format"));

    internal void AppendTo(XmlElement parent)
    {
        var element = parent.Append("saml", "NameID", SamlConstants.Namespaces.Assertion, Value);
        if (Format != null)
        {
            element.SetAttribute("Format", Format);
        }
    }
}
