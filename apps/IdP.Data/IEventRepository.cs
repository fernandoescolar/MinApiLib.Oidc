// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

public interface IEventRepository : IRepository<EventDocument>
{
    /// <summary>The events, the latest first.</summary>
    Task<PagedResult<EventDocument>> SearchAsync(EventSearch search, int skip, int take, CancellationToken cancellationToken);
}
