// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>Deletes the old audit events every hour. MongoDB does it with a TTL index.</summary>
internal sealed class EventRetention(IDbContextFactory<IdPDbContext> contexts, EfStorageOptions options, ILogger<EventRetention> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        try
        {
            do
            {
                try
                {
                    await CleanAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // The database may be back in an hour.
                    logger.LogError(ex, "The old events could not be deleted");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // The host stops.
        }
    }

    private async Task CleanAsync(CancellationToken cancellationToken)
    {
        var oldest = DateTime.UtcNow - options.EventsRetention;
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var deleted = await context.Events.Where(e => e.TimeStamp < oldest).ExecuteDeleteAsync(cancellationToken);
        logger.LogDebug("Deleted {Count} events from before {Oldest}", deleted, oldest);
    }
}
