// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Directories;

/// <summary>
/// Compares the users with their directories when it is time. Two instances may do it at once, which only repeats the work.
/// </summary>
public sealed class DirectorySyncService(IIdPDatabase db, DirectorySync sync, TimeProvider time, ILogger<DirectorySyncService> logger) : BackgroundService
{
    /// <summary>Compares the users of the directories whose interval has passed.</summary>
    public async Task RunDueAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        foreach (var directory in await db.Directories.ListAsync(all => all.Where(d => d.Enabled && d.SyncIntervalMinutes > 0), cancellationToken))
        {
            var alias = directory.Alias;
            var last = await db.DirectorySyncs.FindAsync(s => s.Alias == alias, cancellationToken);
            if (last == null || last.StartedAt.AddMinutes(directory.SyncIntervalMinutes) <= now)
            {
                await sync.RunAsync(directory, cancellationToken);
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunDueAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "The users of the directories could not be compared");
            }
        }
    }
}
