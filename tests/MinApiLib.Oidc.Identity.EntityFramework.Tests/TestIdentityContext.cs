// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.EntityFramework.Tests;

public sealed class TestIdentityContext(DbContextOptions<TestIdentityContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ConfigureOidcIdentity<TestUser, OidcIdentityRole>();
}
