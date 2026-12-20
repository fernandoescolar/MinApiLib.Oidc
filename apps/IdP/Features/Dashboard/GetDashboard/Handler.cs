// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetDashboard;

/// <summary>The numbers of the administration home page, and what the server is.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/dashboard")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .WithName("GetDashboard")
            .WithTags("Dashboard");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var options = request.Options.Value;
        var now = DateTime.UtcNow;
        var dayAgo = now.AddDays(-1);
        var weekAgo = now.Date.AddDays(-6);

        var users = await request.Db.Users.CountDocumentsAsync(FilterDefinition<IdPUser>.Empty, cancellationToken: cancellationToken);
        var disabledUsers = await request.Db.Users.CountDocumentsAsync(u => !u.Enabled, cancellationToken: cancellationToken);
        var newUsers = await request.Db.Users.CountDocumentsAsync(u => u.CreatedAt >= weekAgo, cancellationToken: cancellationToken);
        var clients = await request.Oidc.Clients.CountDocumentsAsync(FilterDefinition<Client>.Empty, cancellationToken: cancellationToken);
        var disabledClients = await request.Oidc.Clients.CountDocumentsAsync(c => !c.Enabled, cancellationToken: cancellationToken);
        var providers = await request.Db.IdentityProviders.CountDocumentsAsync(p => p.Enabled, cancellationToken: cancellationToken);
        var grants = await request.Oidc.PersistedGrants.CountDocumentsAsync(g => g.Expiration == null || g.Expiration > now, cancellationToken: cancellationToken);
        var refreshTokens = await request.Oidc.PersistedGrants.CountDocumentsAsync(
            g => g.Type == "refresh_token" && (g.Expiration == null || g.Expiration > now), cancellationToken: cancellationToken);
        var successes = await request.Db.Events.CountDocumentsAsync(e => e.TimeStamp >= dayAgo && e.EventType == "Success", cancellationToken: cancellationToken);
        var failures = await request.Db.Events.CountDocumentsAsync(e => e.TimeStamp >= dayAgo && (e.EventType == "Failure" || e.EventType == "Error"), cancellationToken: cancellationToken);

        // Sign-ins per day, for the last week.
        var signIns = await CountByDayAsync(request.Db, weekAgo, "User Login Success", cancellationToken);
        var failedSignIns = await CountByDayAsync(request.Db, weekAgo, "User Login Failure", cancellationToken);
        var days = Enumerable.Range(0, 7)
            .Select(i => weekAgo.AddDays(i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .Select(day => new ResponseDay(day, signIns.GetValueOrDefault(day), failedSignIns.GetValueOrDefault(day)))
            .ToList();

        var recent = await request.Db.Events.Find(FilterDefinition<EventDocument>.Empty).SortByDescending(e => e.TimeStamp).Limit(10).ToListAsync(cancellationToken);
        var issuer = await request.Issuer.GetCurrentAsync();

        return Results.Ok(new Response(
            new ResponseServer(options.Name, FlowPages.Version, issuer, issuer.TrimEnd('/') + "/.well-known/openid-configuration", options.Registration.Enabled,
                options.Registration.RequireEmailVerification, !string.IsNullOrWhiteSpace(options.Email.Smtp.Host), options.Events.RetentionDays),
            new ResponseCounts(users, disabledUsers, newUsers, clients, disabledClients, providers, grants, refreshTokens, new ResponseEventCounts(successes, failures)),
            days,
            recent.Select(e => (ResponseEvent)e).ToList()));
    }

    /// <summary>How many events with that name there are per day (yyyy-MM-dd) since a date.</summary>
    private static async Task<Dictionary<string, int>> CountByDayAsync(IdPMongoContext db, DateTime since, string name, CancellationToken cancellationToken)
    {
        var counts = await db.Events.Aggregate()
            .Match(e => e.TimeStamp >= since && e.Name == name)
            .Group(new BsonDocument { ["_id"] = new BsonDocument("$dateToString", new BsonDocument { ["format"] = "%Y-%m-%d", ["date"] = "$TimeStamp" }), ["count"] = new BsonDocument("$sum", 1) })
            .ToListAsync(cancellationToken);
        return counts.ToDictionary(c => c["_id"].AsString, c => c["count"].ToInt32(), StringComparer.Ordinal);
    }
}
