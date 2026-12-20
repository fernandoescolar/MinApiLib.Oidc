// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>Reads XML from the outside without its dangers, and helps to walk and write it.</summary>
internal static class SamlXml
{
    /// <summary>The largest document that is read, in characters.</summary>
    public const int MaxLength = 1024 * 1024;

    /// <summary>
    /// A document without DTD, so without entities that expand or that read files and addresses. Comments go: the text of an
    /// element is the same for whoever reads it, with a comment in the middle or without it.
    /// </summary>
    public static XmlDocument Load(string xml)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            MaxCharactersInDocument = MaxLength
        };

        try
        {
            using var text = new StringReader(xml);
            using var reader = XmlReader.Create(text, settings);
            var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            document.Load(reader);
            return document;
        }
        catch (XmlException ex)
        {
            throw new SamlException("The XML is not valid.", ex);
        }
    }

    public static XmlDocument NewDocument() => new() { PreserveWhitespace = true, XmlResolver = null };

    /// <summary>An identifier that nobody can guess. XML wants it to start with a letter or an underscore.</summary>
    public static string NewId() => "_" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(20));

    public static string Format(DateTimeOffset time) => time.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);

    public static bool Is(this XmlElement element, string name, string ns) => element.LocalName == name && element.NamespaceURI == ns;

    public static IEnumerable<XmlElement> Children(this XmlElement element, string name, string ns)
        => element.ChildNodes.OfType<XmlElement>().Where(child => child.Is(name, ns));

    /// <summary>The child with that name, or <c>null</c>. Two are a mistake, or somebody that tries to confuse.</summary>
    public static XmlElement? Child(this XmlElement element, string name, string ns)
    {
        var children = element.Children(name, ns).Take(2).ToList();
        return children.Count > 1 ? throw new SamlException($"There is more than one {name}.") : children.FirstOrDefault();
    }

    public static string? Attribute(this XmlElement element, string name) => element.HasAttribute(name) ? element.GetAttribute(name) : null;

    public static string RequiredAttribute(this XmlElement element, string name)
        => element.Attribute(name) is { Length: > 0 } value ? value : throw new SamlException($"{element.LocalName} has no {name}.");

    public static bool BooleanAttribute(this XmlElement element, string name) => element.Attribute(name) is "true" or "1";

    public static DateTimeOffset? TimeAttribute(this XmlElement element, string name)
    {
        var value = element.Attribute(name);
        if (value == null)
        {
            return null;
        }

        try
        {
            // Without a time zone it is UTC: SAML has no other.
            return new DateTimeOffset(XmlConvert.ToDateTime(value, XmlDateTimeSerializationMode.Utc), TimeSpan.Zero);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            throw new SamlException($"{name} is not a date.", ex);
        }
    }

    /// <summary>Adds a child at the end.</summary>
    public static XmlElement Append(this XmlElement parent, string prefix, string name, string ns, string? text = null)
    {
        var element = parent.OwnerDocument.CreateElement(prefix, name, ns);
        if (text != null)
        {
            element.AppendChild(parent.OwnerDocument.CreateTextNode(text));
        }

        parent.AppendChild(element);
        return element;
    }

    /// <summary>A new message with what all of them have.</summary>
    public static XmlElement NewMessage(string name, string id, DateTimeOffset time, string issuer, string? destination, string? inResponseTo = null)
    {
        var document = NewDocument();
        var message = document.CreateElement("samlp", name, SamlConstants.Namespaces.Protocol);
        document.AppendChild(message);
        message.SetAttribute("xmlns:saml", SamlConstants.Namespaces.Assertion);
        message.SetAttribute("ID", id);
        message.SetAttribute("Version", "2.0");
        message.SetAttribute("IssueInstant", Format(time));
        if (destination != null)
        {
            message.SetAttribute("Destination", destination);
        }

        if (inResponseTo != null)
        {
            message.SetAttribute("InResponseTo", inResponseTo);
        }

        message.Append("saml", "Issuer", SamlConstants.Namespaces.Assertion, issuer);
        return message;
    }

    /// <summary>Checks that the element is the message expected, of SAML 2.0, and gives its issuer.</summary>
    public static string ReadIssuer(this XmlElement message, string name)
    {
        if (!message.Is(name, SamlConstants.Namespaces.Protocol))
        {
            throw new SamlException($"The message is not a {name}.");
        }

        if (message.Attribute("Version") != "2.0")
        {
            throw new SamlException("The message is not of SAML 2.0.");
        }

        return message.Child("Issuer", SamlConstants.Namespaces.Assertion)?.InnerText.Trim() is { Length: > 0 } issuer
            ? issuer
            : throw new SamlException("The message has no issuer.");
    }
}
