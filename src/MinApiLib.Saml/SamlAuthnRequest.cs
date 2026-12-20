// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>What an application sends to sign a user in (<c>AuthnRequest</c>).</summary>
public sealed record SamlAuthnRequest
{
    /// <summary>Its identifier, which the answer refers to.</summary>
    public required string Id { get; init; }

    /// <summary>The entity identifier of the application.</summary>
    public required string Issuer { get; init; }

    /// <summary>The address it was sent to.</summary>
    public string? Destination { get; init; }

    /// <summary>Where the application wants the answer. Only send it there when the address is registered.</summary>
    public string? AssertionConsumerServiceUrl { get; init; }

    /// <summary>The number of the registered address where it wants the answer.</summary>
    public int? AssertionConsumerServiceIndex { get; init; }

    /// <summary>How it wants the answer, one of <see cref="SamlConstants.Bindings"/>.</summary>
    public string? ProtocolBinding { get; init; }

    /// <summary>The format it wants for the identifier of the user.</summary>
    public string? NameIdFormat { get; init; }

    /// <summary>The user must sign in again.</summary>
    public bool ForceAuthn { get; init; }

    /// <summary>The server must answer without asking anything to the user.</summary>
    public bool IsPassive { get; init; }

    /// <summary>The user the application expects.</summary>
    public string? LoginHint { get; init; }

    /// <summary>The ways to sign in that are fine, any of them. Empty when all are.</summary>
    public IReadOnlyList<string> AuthenticationContexts { get; init; } = [];

    /// <summary>Reads the request.</summary>
    /// <exception cref="SamlException">It is not valid.</exception>
    public static SamlAuthnRequest Read(SamlMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        const string samlp = SamlConstants.Namespaces.Protocol;
        const string saml = SamlConstants.Namespaces.Assertion;
        var xml = message.Xml;
        var issuer = xml.ReadIssuer("AuthnRequest");
        var context = xml.Child("RequestedAuthnContext", samlp);

        return new()
        {
            Id = xml.RequiredAttribute("ID"),
            Issuer = issuer,
            Destination = xml.Attribute("Destination"),
            AssertionConsumerServiceUrl = xml.Attribute("AssertionConsumerServiceURL"),
            AssertionConsumerServiceIndex = ReadIndex(xml),
            ProtocolBinding = xml.Attribute("ProtocolBinding"),
            NameIdFormat = xml.Child("NameIDPolicy", samlp)?.Attribute("Format"),
            ForceAuthn = xml.BooleanAttribute("ForceAuthn"),
            IsPassive = xml.BooleanAttribute("IsPassive"),
            LoginHint = xml.Child("Subject", saml)?.Child("NameID", saml)?.InnerText.Trim(),
            AuthenticationContexts = context?.Children("AuthnContextClassRef", saml).Select(c => c.InnerText.Trim()).ToList() ?? []
        };
    }

    private static int? ReadIndex(XmlElement xml)
    {
        var value = xml.Attribute("AssertionConsumerServiceIndex");
        if (value == null)
        {
            return null;
        }

        return ushort.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var index) ? index : throw new SamlException("AssertionConsumerServiceIndex is not a number.");
    }
}
