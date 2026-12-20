// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.EntityFramework.Tests;

public sealed class UserEntity
{
    public string Id { get; set; } = default!;

    public string UserName { get; set; } = default!;

    public string NormalizedUserName { get; set; } = default!;

    public string? Email { get; set; }

    public string? ExternalId { get; set; }

    public bool Enabled { get; set; }

    public DateTime? CreatedAt { get; set; }

    public List<string> Groups { get; set; } = [];

    public List<string> Roles { get; set; } = [];
}
