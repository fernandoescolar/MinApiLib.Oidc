// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>
/// What the identity provider keeps in its database, whichever it is. It is a singleton and safe for concurrent requests.
/// </summary>
public interface IIdPDatabase
{
    IUserRepository Users { get; }

    IRepository<IdPRole> Roles { get; }

    IGroupRepository Groups { get; }

    IRepository<IdentityProviderDocument> IdentityProviders { get; }

    IRepository<DirectoryDocument> Directories { get; }

    IRepository<DirectorySyncDocument> DirectorySyncs { get; }

    IRepository<ScimTokenDocument> ScimTokens { get; }

    IRepository<LdapAccountDocument> LdapAccounts { get; }

    IRepository<SamlApplicationDocument> SamlApplications { get; }

    IRepository<SamlCertificateDocument> SamlCertificates { get; }

    IRepository<SetupCodeDocument> SetupCodes { get; }

    IEventRepository Events { get; }

    IClientRepository Clients { get; }

    IConfigurationRepository<IdentityResource> IdentityResources { get; }

    IConfigurationRepository<ApiScope> ApiScopes { get; }

    IConfigurationRepository<ApiResource> ApiResources { get; }

    IConfigurationRepository<TrustedIssuer> TrustedIssuers { get; }

    IGrantRepository Grants { get; }

    /// <summary>Creates what is missing: the indexes of MongoDB, or the tables. Runs before anything else at startup.</summary>
    Task InitializeAsync(CancellationToken cancellationToken);

    /// <summary>Checks that the database answers; throws when it does not.</summary>
    Task PingAsync(CancellationToken cancellationToken);
}
