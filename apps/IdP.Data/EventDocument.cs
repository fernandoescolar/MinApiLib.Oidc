// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>An audit event: the fields the administration console filters on, and the whole event as JSON.</summary>
public sealed class EventDocument
{
    /// <summary>Assigned by the database when the event is stored.</summary>
    public string Id { get; set; } = default!;

    public string Category { get; set; } = default!;

    public string Name { get; set; } = default!;

    public string EventType { get; set; } = default!;

    public int EventId { get; set; }

    public string? Message { get; set; }

    public DateTime TimeStamp { get; set; }

    public string? ActivityId { get; set; }

    public string? RemoteIpAddress { get; set; }

    public string? SubjectId { get; set; }

    public string? ClientId { get; set; }

    public string? Username { get; set; }

    /// <summary>The whole event, as JSON.</summary>
    public string Details { get; set; } = "{}";
}
