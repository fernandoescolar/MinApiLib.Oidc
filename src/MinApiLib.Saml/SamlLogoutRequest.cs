// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>Asks to close the session of a user (<c>LogoutRequest</c>).</summary>
public sealed record SamlLogoutRequest
{
    /// <summary>Its identifier, which the answer refers to.</summary>
    public string Id { get; init; } = SamlXml.NewId();

    /// <summary>The entity identifier of who sends it.</summary>
    public required string Issuer { get; init; }

    /// <summary>The address it was sent to.</summary>
    public string? Destination { get; init; }

    /// <summary>When it was written.</summary>
    public DateTimeOffset IssueInstant { get; init; }

    /// <summary>When it stops being valid.</summary>
    public DateTimeOffset? NotOnOrAfter { get; init; }

    /// <summary>The user.</summary>
    public required SamlNameId NameId { get; init; }

    /// <summary>The sessions to close. Empty for all of them.</summary>
    public IReadOnlyList<string> SessionIndexes { get; init; } = [];

    /// <summary>Reads the request.</summary>
    /// <exception cref="SamlException">It is not valid.</exception>
    public static SamlLogoutRequest Read(SamlMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var xml = message.Xml;
        var issuer = xml.ReadIssuer("LogoutRequest");
        var nameId = xml.Child("NameID", SamlConstants.Namespaces.Assertion) ?? throw new SamlException("The LogoutRequest has no NameID that can be read.");

        return new()
        {
            Id = xml.RequiredAttribute("ID"),
            Issuer = issuer,
            Destination = xml.Attribute("Destination"),
            IssueInstant = xml.TimeAttribute("IssueInstant") ?? throw new SamlException("The LogoutRequest has no IssueInstant."),
            NotOnOrAfter = xml.TimeAttribute("NotOnOrAfter"),
            NameId = SamlNameId.Read(nameId),
            SessionIndexes = xml.Children("SessionIndex", SamlConstants.Namespaces.Protocol).Select(s => s.InnerText.Trim()).ToList()
        };
    }

    /// <summary>The XML, without signature.</summary>
    public XmlElement ToXml()
    {
        var message = SamlXml.NewMessage("LogoutRequest", Id, IssueInstant, Issuer, Destination);
        if (NotOnOrAfter is { } end)
        {
            message.SetAttribute("NotOnOrAfter", SamlXml.Format(end));
        }

        NameId.AppendTo(message);
        foreach (var index in SessionIndexes)
        {
            message.Append("samlp", "SessionIndex", SamlConstants.Namespaces.Protocol, index);
        }

        return message;
    }
}
