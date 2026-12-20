// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>The searches of SCIM, whose filters each database translates in its own way.</summary>
public interface IScimDirectory
{
    Task<PagedResult<IdPUser>> SearchUsersAsync(ScimQuery query, CancellationToken cancellationToken);

    Task<PagedResult<IdPGroup>> SearchGroupsAsync(ScimQuery query, CancellationToken cancellationToken);
}
