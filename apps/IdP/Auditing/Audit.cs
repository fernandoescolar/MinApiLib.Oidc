// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Auditing;

/// <summary>What an administrator or a provisioning system did, for the audit log.</summary>
public static class Audit
{
    public static Task RaiseAsync(IEventService events, HttpContext http, string name, string message, string? subjectId = null, string? username = null, string? clientId = null)
        => events.RaiseAsync(new AuditEvent(name, subjectId, username, http.User.GetSubjectId(), message, clientId: clientId));
}
