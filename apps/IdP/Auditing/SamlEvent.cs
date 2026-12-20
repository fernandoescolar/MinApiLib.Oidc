// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Auditing;

/// <summary>What happened with an application of SAML.</summary>
public sealed class SamlEvent : Event
{
    public const string CategoryName = "SAML";

    private SamlEvent(string name, EventTypes type, int id, string message, string? subjectId, string? username, string? clientId)
        : base(CategoryName, name, type, id, message)
    {
        SubjectId = subjectId;
        Username = username;
        ClientId = clientId;
    }

    public string? SubjectId { get; }

    public string? Username { get; }

    public string? ClientId { get; }

    /// <summary>The application got an assertion of the user.</summary>
    public static SamlEvent SignedIn(string clientId, string subjectId, string? username)
        => new("SAML Sign-in Success", EventTypes.Success, 10100, "Assertion issued", subjectId, username, clientId);

    /// <summary>The application got an answer without an assertion.</summary>
    public static SamlEvent NotSignedIn(string clientId, string reason, string? subjectId = null)
        => new("SAML Sign-in Failure", EventTypes.Failure, 10101, reason, subjectId, null, clientId);

    /// <summary>A message that is not valid, from who says to be an application.</summary>
    public static SamlEvent Refused(string reason)
        => new("SAML Message Refused", EventTypes.Failure, 10102, reason, null, null, null);
}
