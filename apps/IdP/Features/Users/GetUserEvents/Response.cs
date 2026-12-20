// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetUserEvents;

public sealed record ResponseItem(string Id, string Category, string Name, string EventType, int EventId, string? Message, DateTime TimeStamp, string? ActivityId,
    string? RemoteIpAddress, string? SubjectId, string? ClientId, string? Username, JsonNode? Details)
{
    public static implicit operator ResponseItem(EventDocument e)
        => new(e.Id.ToString(), e.Category, e.Name, e.EventType, e.EventId, e.Message, e.TimeStamp, e.ActivityId, e.RemoteIpAddress, e.SubjectId, e.ClientId, e.Username,
            EventDetails.ToJson(e.Details));
}
