// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetDashboard;

public sealed record Response(ResponseServer Server, ResponseCounts Counts, IReadOnlyList<ResponseDay> SignInsByDay, IReadOnlyList<ResponseEvent> RecentEvents);

public sealed record ResponseServer(string Name, string Version, string Issuer, string Discovery, bool RegistrationEnabled, bool RequireEmailVerification,
    bool EmailConfigured, int EventsRetentionDays);

public sealed record ResponseCounts(long Users, long DisabledUsers, long NewUsersThisWeek, long Clients, long DisabledClients, long IdentityProviders, long ActiveGrants, long RefreshTokens,
    ResponseEventCounts EventsLast24h);

public sealed record ResponseEventCounts(long Successes, long Failures);

public sealed record ResponseDay(string Date, int SignIns, int Failures);

public sealed record ResponseEvent(string Id, string Category, string Name, string EventType, int EventId, string? Message, DateTime TimeStamp, string? ActivityId,
    string? RemoteIpAddress, string? SubjectId, string? ClientId, string? Username, JsonNode? Details)
{
    public static implicit operator ResponseEvent(EventDocument e)
        => new(e.Id.ToString(), e.Category, e.Name, e.EventType, e.EventId, e.Message, e.TimeStamp, e.ActivityId, e.RemoteIpAddress, e.SubjectId, e.ClientId, e.Username,
            EventDetails.ToJson(e.Details));
}
