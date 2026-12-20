// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>Shared by the slices that list events with their details: the audit log, the dashboard and a user's activity.</summary>
public static class EventDetails
{
    private static readonly JsonWriterSettings Relaxed = new() { OutputMode = JsonOutputMode.RelaxedExtendedJson };

    /// <summary>The details of an event, stored as BSON, as JSON.</summary>
    public static JsonNode? ToJson(BsonDocument details) => JsonNode.Parse(details.ToJson(Relaxed));
}
