// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// A context with the tables of the server only. To keep them with your own tables, call
/// <see cref="OidcServerModelBuilderExtensions.ConfigureOidcServer"/> from your context instead.
/// </summary>
/// <remarks>
/// The package has no migrations, because they depend on the provider: create them in your project, with
/// <c>MigrationsAssembly</c>.
/// </remarks>
public class OidcServerDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OidcServerDbContext"/> class.
    /// </summary>
    public OidcServerDbContext(DbContextOptions<OidcServerDbContext> options)
        : base(options)
    {
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureOidcServer();
    }
}
