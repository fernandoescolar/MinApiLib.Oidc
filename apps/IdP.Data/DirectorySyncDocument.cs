// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>The last comparison of the users with their directory.</summary>
public sealed class DirectorySyncDocument
{
    /// <summary>The alias of the directory.</summary>
    public string Alias { get; set; } = default!;

    public DateTime StartedAt { get; set; }

    public DateTime? FinishedAt { get; set; }

    /// <summary>How many users changed.</summary>
    public int Updated { get; set; }

    /// <summary>How many users are no longer in the directory, and were disabled.</summary>
    public int Disabled { get; set; }

    /// <summary>Why it failed, or which users could not be saved.</summary>
    public string? Error { get; set; }
}
