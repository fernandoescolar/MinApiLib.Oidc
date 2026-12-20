// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// Deletes the expired grants and device codes. Several instances can run it at once: each deletes what is left.
/// </summary>
internal sealed partial class ExpiredGrantCleanup<TContext>(IDbContextFactory<TContext> contexts, EfStoreOptions options, TimeProvider time, ILogger<ExpiredGrantCleanup<TContext>> logger)
    : BackgroundService
    where TContext : DbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.CleanupInterval, time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    Deleted(logger, await CleanAsync(stoppingToken));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // The database may be back at the next tick.
                    Failed(logger, ex);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The host stops.
        }
    }

    internal async Task<int> CleanAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<PersistedGrantEntity>().Where(g => g.Expiration != null && g.Expiration < now).ExecuteDeleteAsync(cancellationToken)
            + await context.Set<DeviceFlowEntity>().Where(d => d.Expiration < now).ExecuteDeleteAsync(cancellationToken);
    }

    [LoggerMessage(0x7200, LogLevel.Debug, "Deleted {count} expired grants and device codes")]
    private static partial void Deleted(ILogger logger, int count);

    [LoggerMessage(0x7201, LogLevel.Error, "The expired grants could not be deleted")]
    private static partial void Failed(ILogger logger, Exception exception);
}
