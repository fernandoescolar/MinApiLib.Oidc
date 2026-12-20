// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>The persisted grants of the server, for the administration console. The server writes them.</summary>
public interface IGrantRepository
{
    /// <summary>The grants, the latest first.</summary>
    Task<PagedResult<PersistedGrant>> SearchAsync(GrantSearch search, int skip, int take, CancellationToken cancellationToken);

    /// <summary>How many grants of that type, or of any type, have not expired.</summary>
    Task<long> CountActiveAsync(string? type, CancellationToken cancellationToken);
}
