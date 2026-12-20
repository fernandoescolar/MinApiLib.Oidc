// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

public interface IClientRepository : IConfigurationRepository<Client>
{
    /// <summary>The clients whose id or name contains the text, whatever the case, in order of id.</summary>
    Task<PagedResult<Client>> SearchAsync(string? text, int skip, int take, CancellationToken cancellationToken);

    /// <summary>The names of those clients, by id; a client that does not exist is not there.</summary>
    Task<Dictionary<string, string?>> NamesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken);

    /// <summary>How many clients are enabled or disabled, or exist at all when it is null.</summary>
    Task<long> CountAsync(bool? enabled, CancellationToken cancellationToken);
}
