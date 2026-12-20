// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>The answer to a <see cref="SamlLogoutRequest"/> (<c>LogoutResponse</c>).</summary>
public sealed record SamlLogoutResponse
{
    /// <summary>Its identifier.</summary>
    public string Id { get; init; } = SamlXml.NewId();

    /// <summary>The entity identifier of who sends it.</summary>
    public required string Issuer { get; init; }

    /// <summary>The address it was sent to.</summary>
    public string? Destination { get; init; }

    /// <summary>When it was written.</summary>
    public DateTimeOffset IssueInstant { get; init; }

    /// <summary>The identifier of the request.</summary>
    public string? InResponseTo { get; init; }

    /// <summary>How it went.</summary>
    public required SamlStatus Status { get; init; }

    /// <summary>Reads the answer.</summary>
    /// <exception cref="SamlException">It is not valid.</exception>
    public static SamlLogoutResponse Read(SamlMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var xml = message.Xml;
        var issuer = xml.ReadIssuer("LogoutResponse");
        return new()
        {
            Id = xml.RequiredAttribute("ID"),
            Issuer = issuer,
            Destination = xml.Attribute("Destination"),
            IssueInstant = xml.TimeAttribute("IssueInstant") ?? throw new SamlException("The LogoutResponse has no IssueInstant."),
            InResponseTo = xml.Attribute("InResponseTo"),
            Status = SamlStatus.Read(xml)
        };
    }

    /// <summary>The XML, without signature.</summary>
    public XmlElement ToXml()
    {
        var message = SamlXml.NewMessage("LogoutResponse", Id, IssueInstant, Issuer, Destination, InResponseTo);
        Status.AppendTo(message);
        return message;
    }
}
