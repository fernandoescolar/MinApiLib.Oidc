// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.EntityFramework.Tests;

public sealed class ScimTestContext(DbContextOptions<ScimTestContext> options) : DbContext(options)
{
    public DbSet<UserEntity> Users => Set<UserEntity>();
}
