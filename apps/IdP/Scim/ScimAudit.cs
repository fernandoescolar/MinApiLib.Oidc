// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>What the SCIM providers share: the audit trail of what a provisioning system did.</summary>
public static class ScimAudit
{
    public static Task RaiseAsync(IEventService events, ScimContext context, string name, string? subjectId, string? username)
        => Audit.RaiseAsync(events, context.Http, name, $"By SCIM provisioning ({context.Http.User.Identity?.Name ?? context.Http.User.GetSubjectId()})", subjectId, username);
}
