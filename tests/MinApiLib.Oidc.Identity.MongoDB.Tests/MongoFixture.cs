// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

[assembly: AssemblyFixture(typeof(MinApiLib.Oidc.Identity.MongoDB.Tests.MongoFixture))]

namespace MinApiLib.Oidc.Identity.MongoDB.Tests;

/// <summary>
/// One MongoDB container for the test run. Each test uses its own database.
/// </summary>
public sealed class MongoFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _container = new MongoDbBuilder("mongo:8.0").Build();

    public IMongoClient Client { get; private set; } = default!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        Client = new MongoClient(_container.GetConnectionString());
    }

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
