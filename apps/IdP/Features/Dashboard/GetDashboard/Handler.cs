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

        var users = await request.Db.Users.CountAsync(u => true, cancellationToken);
        var disabledUsers = await request.Db.Users.CountAsync(u => !u.Enabled, cancellationToken);
        var newUsers = await request.Db.Users.CountAsync(u => u.CreatedAt >= weekAgo, cancellationToken);
        var clients = await request.Db.Clients.CountAsync(null, cancellationToken);
        var disabledClients = await request.Db.Clients.CountAsync(false, cancellationToken);
        var providers = await request.Db.IdentityProviders.CountAsync(p => p.Enabled, cancellationToken);
        var grants = await request.Db.Grants.CountActiveAsync(null, cancellationToken);
        var refreshTokens = await request.Db.Grants.CountActiveAsync("refresh_token", cancellationToken);
        var successes = await request.Db.Events.CountAsync(e => e.TimeStamp >= dayAgo && e.EventType == "Success", cancellationToken);
        var failures = await request.Db.Events.CountAsync(e => e.TimeStamp >= dayAgo && (e.EventType == "Failure" || e.EventType == "Error"), cancellationToken);

        // Sign-ins per day, for the last week.
        var signIns = await CountByDayAsync(request.Db, weekAgo, "User Login Success", cancellationToken);
        var failedSignIns = await CountByDayAsync(request.Db, weekAgo, "User Login Failure", cancellationToken);
        var days = Enumerable.Range(0, 7)
            .Select(i => weekAgo.AddDays(i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .Select(day => new ResponseDay(day, signIns.GetValueOrDefault(day), failedSignIns.GetValueOrDefault(day)))
            .ToList();

        var recent = await request.Db.Events.ListAsync(events => events.OrderByDescending(e => e.TimeStamp).Take(10), cancellationToken);
        var issuer = await request.Issuer.GetCurrentAsync();

        return Results.Ok(new Response(
            new ResponseServer(options.Name, FlowPages.Version, issuer, issuer.TrimEnd('/') + "/.well-known/openid-configuration", options.Registration.Enabled,
                options.Registration.RequireEmailVerification, !string.IsNullOrWhiteSpace(options.Email.Smtp.Host), options.Events.RetentionDays),
            new ResponseCounts(users, disabledUsers, newUsers, clients, disabledClients, providers, grants, refreshTokens, new ResponseEventCounts(successes, failures)),
            days,
            recent.Select(e => (ResponseEvent)e).ToList(),
            await GetSamlCertificateEndAsync(request, cancellationToken)));
    }

    private static async Task<DateTime?> GetSamlCertificateEndAsync(Request request, CancellationToken cancellationToken)
    {
        if (!await request.Db.SamlApplications.AnyAsync(a => true, cancellationToken))
        {
            return null;
        }

        var active = (await request.SamlCertificates.ListAsync(cancellationToken))[0];
        return request.SamlCertificates.EndsSoon(active) ? active.ExpiresAt : null;
    }

    /// <summary>How many events with that name there are per day (yyyy-MM-dd) since a date.</summary>
    private static async Task<Dictionary<string, int>> CountByDayAsync(IIdPDatabase db, DateTime since, string name, CancellationToken cancellationToken)
    {
        var counts = await db.Events.ListAsync(
            events => events.Where(e => e.TimeStamp >= since && e.Name == name).GroupBy(e => e.TimeStamp.Date).Select(day => new { Day = day.Key, Count = day.Count() }),
            cancellationToken);
        return counts.ToDictionary(c => c.Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), c => c.Count, StringComparer.Ordinal);
    }
}
