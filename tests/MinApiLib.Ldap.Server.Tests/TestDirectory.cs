// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

/// <summary>The data of the test server, and what was asked of it.</summary>
public sealed class TestDirectory
{
    public List<string> Users { get; } = [.. Enumerable.Range(1, 25).Select(i => $"user{i:00}"), "Doe, John"];

    public Dictionary<string, string[]> Groups { get; } = new() { ["admins"] = ["user01", "user02"], ["staff"] = ["user01"] };

    /// <summary>How many entries the containers returned.</summary>
    public int Read { get; set; }

    /// <summary>The accounts are no longer valid.</summary>
    public bool Revoked { get; set; }

    public Func<CancellationToken, Task>? BeforeEntry { get; set; }
}
