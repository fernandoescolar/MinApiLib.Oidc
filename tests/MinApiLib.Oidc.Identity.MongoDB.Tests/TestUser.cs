// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB.Tests;

/// <summary>
/// A user type of an application, with a field of its own.
/// </summary>
public sealed class TestUser : MongoIdentityUser
{
    public string? Department { get; set; }
}
