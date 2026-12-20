// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>The configuration of the server: clients, resources and trusted issuers, each by its id.</summary>
public interface IConfigurationRepository<T>
    where T : class
{
    Task<T?> FindAsync(string id, CancellationToken cancellationToken);

    /// <summary>All of them, in order of id.</summary>
    Task<List<T>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Creates or replaces it; answers whether it was created.</summary>
    Task<bool> SaveAsync(T item, CancellationToken cancellationToken);

    /// <summary>Deletes it; answers whether it existed.</summary>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken);
}
