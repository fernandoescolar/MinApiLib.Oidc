// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetOwnEvents;

/// <summary>An event of the user's own activity: less than what the audit log shows to an administrator.</summary>
public sealed record ResponseItem(string Id, string Category, string Name, string EventType, string? Message, DateTime TimeStamp, string? RemoteIpAddress, string? ClientId)
{
    public static implicit operator ResponseItem(EventDocument e)
        => new(e.Id.ToString(), e.Category, e.Name, e.EventType, e.Message, e.TimeStamp, e.RemoteIpAddress, e.ClientId);
}
