// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Startup;

/// <summary>
/// Creates or updates the database before any other service of the host starts: the data protection keys, the signing
/// keys and the external providers are read from it. Register it first.
/// </summary>
internal sealed class StorageInitializer(IIdPDatabase database) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => database.InitializeAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
