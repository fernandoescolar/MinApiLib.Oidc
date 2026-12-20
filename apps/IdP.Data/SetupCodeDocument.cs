// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>
/// A code that lets whoever has it create the first administrator. Each instance that starts without an administrator
/// writes one of its own to its log; they all end when one is used.
/// </summary>
public sealed class SetupCodeDocument
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>The SHA-256 of the code, in Base64: the code itself is only in the log.</summary>
    public string Hash { get; set; } = default!;

    public DateTime ExpiresAt { get; set; }
}
