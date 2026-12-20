// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Auditing;

/// <summary>An event of the identity provider itself: account and administration changes.</summary>
public sealed class AuditEvent : Event
{
    public const string CategoryName = "Administration";

    public AuditEvent(string name, string? subjectId, string? username, string? actor, string message, bool success = true, string? clientId = null)
        : base(CategoryName, name, success ? EventTypes.Success : EventTypes.Failure, 10000, message)
    {
        SubjectId = subjectId;
        Username = username;
        Actor = actor;
        ClientId = clientId;
    }

    /// <summary>The user the event is about.</summary>
    public string? SubjectId { get; }

    public string? Username { get; }

    /// <summary>Who did it: the user, or an administrator.</summary>
    public string? Actor { get; }

    public string? ClientId { get; }
}
