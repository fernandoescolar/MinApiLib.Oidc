// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal sealed class EfIdPDatabase(IDbContextFactory<IdPDbContext> contexts) : IIdPDatabase
{
    public IUserRepository Users { get; } = new EfUserRepository(contexts);

    public IRepository<IdPRole> Roles { get; } = new EfRepository<IdPRole>(contexts);

    public IGroupRepository Groups { get; } = new EfGroupRepository(contexts);

    public IRepository<IdentityProviderDocument> IdentityProviders { get; } = new EfRepository<IdentityProviderDocument>(contexts);

    public IRepository<DirectoryDocument> Directories { get; } = new EfRepository<DirectoryDocument>(contexts);

    public IRepository<DirectorySyncDocument> DirectorySyncs { get; } = new EfRepository<DirectorySyncDocument>(contexts);

    public IRepository<ScimTokenDocument> ScimTokens { get; } = new EfRepository<ScimTokenDocument>(contexts);

    public IRepository<LdapAccountDocument> LdapAccounts { get; } = new EfRepository<LdapAccountDocument>(contexts);

    public IRepository<SamlApplicationDocument> SamlApplications { get; } = new EfRepository<SamlApplicationDocument>(contexts);

    public IRepository<SamlCertificateDocument> SamlCertificates { get; } = new EfRepository<SamlCertificateDocument>(contexts);

    public IRepository<SetupCodeDocument> SetupCodes { get; } = new EfRepository<SetupCodeDocument>(contexts);

    public IEventRepository Events { get; } = new EfEventRepository(contexts);

    public IClientRepository Clients { get; } = new EfClientRepository(contexts);

    public IConfigurationRepository<IdentityResource> IdentityResources { get; } = new EfConfigurationRepository<IdentityResource, IdentityResourceEntity>(
        contexts, id => r => r.Name == id, r => r.Name, r => r.ToModel(), (db, resource, ct) => db.UpsertAsync(resource, ct));

    public IConfigurationRepository<ApiScope> ApiScopes { get; } = new EfConfigurationRepository<ApiScope, ApiScopeEntity>(
        contexts, id => s => s.Name == id, s => s.Name, s => s.ToModel(), (db, scope, ct) => db.UpsertAsync(scope, ct));

    public IConfigurationRepository<ApiResource> ApiResources { get; } = new EfConfigurationRepository<ApiResource, ApiResourceEntity>(
        contexts, id => r => r.Name == id, r => r.Name, r => r.ToModel(), (db, resource, ct) => db.UpsertAsync(resource, ct));

    public IConfigurationRepository<TrustedIssuer> TrustedIssuers { get; } = new EfConfigurationRepository<TrustedIssuer, TrustedIssuerEntity>(
        contexts, id => i => i.Issuer == id, i => i.Issuer, i => i.ToModel(), (db, issuer, ct) => db.UpsertAsync(issuer, ct));

    public IGrantRepository Grants { get; } = new EfGrantRepository(contexts);

    /// <summary>Applies the pending migrations. A lock in the database lets several instances start at once.</summary>
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
    }

    public async Task PingAsync(CancellationToken cancellationToken)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);
    }
}
