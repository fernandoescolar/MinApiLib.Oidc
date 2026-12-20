// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

internal sealed class MongoIdPDatabase(IdPMongoContext context, OidcServerMongoContext server, MongoStorageOptions options) : IIdPDatabase
{
    public IUserRepository Users { get; } = new MongoUserRepository(context.Users);

    public IRepository<IdPRole> Roles { get; } = new MongoRepository<IdPRole>(context.Roles);

    public IGroupRepository Groups { get; } = new MongoGroupRepository(context.Groups);

    public IRepository<IdentityProviderDocument> IdentityProviders { get; } = new MongoRepository<IdentityProviderDocument>(context.IdentityProviders);

    public IRepository<DirectoryDocument> Directories { get; } = new MongoRepository<DirectoryDocument>(context.Directories);

    public IRepository<DirectorySyncDocument> DirectorySyncs { get; } = new MongoRepository<DirectorySyncDocument>(context.DirectorySyncs);

    public IRepository<ScimTokenDocument> ScimTokens { get; } = new MongoRepository<ScimTokenDocument>(context.ScimTokens);

    public IRepository<LdapAccountDocument> LdapAccounts { get; } = new MongoRepository<LdapAccountDocument>(context.LdapAccounts);

    public IRepository<SamlApplicationDocument> SamlApplications { get; } = new MongoRepository<SamlApplicationDocument>(context.SamlApplications);

    public IRepository<SamlCertificateDocument> SamlCertificates { get; } = new MongoRepository<SamlCertificateDocument>(context.SamlCertificates);

    public IRepository<SetupCodeDocument> SetupCodes { get; } = new MongoRepository<SetupCodeDocument>(context.SetupCodes);

    public IEventRepository Events { get; } = new MongoEventRepository(context.Events);

    public IClientRepository Clients { get; } = new MongoClientRepository(server.Clients);

    public IConfigurationRepository<IdentityResource> IdentityResources { get; } = new MongoConfigurationRepository<IdentityResource>(server.IdentityResources, r => r.Name);

    public IConfigurationRepository<ApiScope> ApiScopes { get; } = new MongoConfigurationRepository<ApiScope>(server.ApiScopes, s => s.Name);

    public IConfigurationRepository<ApiResource> ApiResources { get; } = new MongoConfigurationRepository<ApiResource>(server.ApiResources, r => r.Name);

    public IConfigurationRepository<TrustedIssuer> TrustedIssuers { get; } = new MongoConfigurationRepository<TrustedIssuer>(server.TrustedIssuers, i => i.Issuer);

    public IGrantRepository Grants { get; } = new MongoGrantRepository(server.PersistedGrants);

    public Task InitializeAsync(CancellationToken cancellationToken) => context.CreateIndexesAsync(options.EventsRetention, cancellationToken);

    public Task PingAsync(CancellationToken cancellationToken)
        => context.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken);
}
