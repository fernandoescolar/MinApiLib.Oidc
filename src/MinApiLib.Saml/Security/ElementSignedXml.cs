// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Security;

/// <summary>
/// The signature of one element. Whatever identifier it refers to, what is digested is that element: nobody can move the
/// signed one to another place of the document and leave a false one where it was.
/// </summary>
internal sealed class ElementSignedXml(XmlElement element) : SignedXml(element)
{
    private readonly XmlElement _element = element;

    public override XmlElement? GetIdElement(XmlDocument? document, string idValue)
        => _element.GetAttribute("ID") == idValue ? _element : null;
}
