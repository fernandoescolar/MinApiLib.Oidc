// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>What the identity provider says of a user to one application, for a few minutes.</summary>
public sealed record SamlAssertion
{
    // The clock of the application may be a little behind.
    private static readonly TimeSpan Skew = TimeSpan.FromMinutes(1);

    /// <summary>The entity identifier of the application: nobody else can use the assertion.</summary>
    public required string Audience { get; init; }

    /// <summary>The user.</summary>
    public required SamlNameId NameId { get; init; }

    /// <summary>When the user signed in.</summary>
    public required DateTimeOffset AuthenticatedAt { get; init; }

    /// <summary>The session, which a logout refers to.</summary>
    public required string SessionIndex { get; init; }

    /// <summary>How the user signed in, one of <see cref="SamlConstants.AuthenticationContexts"/>.</summary>
    public string AuthenticationContext { get; init; } = SamlConstants.AuthenticationContexts.Unspecified;

    /// <summary>How long the application has to use the assertion.</summary>
    public TimeSpan Lifetime { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>What it says of the user.</summary>
    public IReadOnlyList<SamlClaim> Attributes { get; init; } = [];

    internal XmlElement AppendTo(XmlElement response, string issuer, string destination, string? inResponseTo, DateTimeOffset now)
    {
        const string saml = SamlConstants.Namespaces.Assertion;
        var end = SamlXml.Format(now + Lifetime);

        var assertion = response.Append("saml", "Assertion", saml);
        assertion.SetAttribute("ID", SamlXml.NewId());
        assertion.SetAttribute("Version", "2.0");
        assertion.SetAttribute("IssueInstant", SamlXml.Format(now));
        assertion.Append("saml", "Issuer", saml, issuer);

        var subject = assertion.Append("saml", "Subject", saml);
        NameId.AppendTo(subject);
        var confirmation = subject.Append("saml", "SubjectConfirmation", saml);
        confirmation.SetAttribute("Method", "urn:oasis:names:tc:SAML:2.0:cm:bearer");
        var data = confirmation.Append("saml", "SubjectConfirmationData", saml);
        data.SetAttribute("NotOnOrAfter", end);
        data.SetAttribute("Recipient", destination);
        if (inResponseTo != null)
        {
            data.SetAttribute("InResponseTo", inResponseTo);
        }

        var conditions = assertion.Append("saml", "Conditions", saml);
        conditions.SetAttribute("NotBefore", SamlXml.Format(now - Skew));
        conditions.SetAttribute("NotOnOrAfter", end);
        conditions.Append("saml", "AudienceRestriction", saml).Append("saml", "Audience", saml, Audience);

        var statement = assertion.Append("saml", "AuthnStatement", saml);
        statement.SetAttribute("AuthnInstant", SamlXml.Format(AuthenticatedAt));
        statement.SetAttribute("SessionIndex", SessionIndex);
        statement.Append("saml", "AuthnContext", saml).Append("saml", "AuthnContextClassRef", saml, AuthenticationContext);

        AppendAttributes(assertion);
        return assertion;
    }

    private void AppendAttributes(XmlElement assertion)
    {
        // The schema does not allow a statement without attributes.
        if (Attributes.Count == 0)
        {
            return;
        }

        const string saml = SamlConstants.Namespaces.Assertion;
        var statement = assertion.Append("saml", "AttributeStatement", saml);
        foreach (var attribute in Attributes)
        {
            var element = statement.Append("saml", "Attribute", saml);
            element.SetAttribute("Name", attribute.Name);
            element.SetAttribute("NameFormat", attribute.NameFormat ?? SamlConstants.AttributeNameFormats.Unspecified);
            if (attribute.FriendlyName != null)
            {
                element.SetAttribute("FriendlyName", attribute.FriendlyName);
            }

            foreach (var value in attribute.Values)
            {
                element.Append("saml", "AttributeValue", saml, value);
            }
        }
    }
}
