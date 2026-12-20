// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The last comparison of the users with the directory.</summary>
public sealed record DirectorySyncModel(DateTime StartedAt, DateTime? FinishedAt, int Updated, int Disabled, string? Error)
{
    public static DirectorySyncModel From(DirectorySyncDocument sync) => new(sync.StartedAt, sync.FinishedAt, sync.Updated, sync.Disabled, sync.Error);
}
