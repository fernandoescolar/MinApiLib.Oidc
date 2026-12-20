// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

/// <summary>
/// The collections of the identity provider that are not part of the OpenID Connect server's stores: users, roles,
/// groups, external identity providers, audit events, SCIM tokens and data protection keys. They live in the same database as
/// <see cref="OidcServerMongoContext"/>.
/// </summary>
public sealed class IdPMongoContext
{
    public IdPMongoContext(IMongoDatabase database)
    {
        MongoClassMaps.Register();
        Database = database;
        Users = database.GetCollection<IdPUser>("users");
        Roles = database.GetCollection<IdPRole>("roles");
        Groups = database.GetCollection<IdPGroup>("groups");
        IdentityProviders = database.GetCollection<IdentityProviderDocument>("identityProviders");
        Directories = database.GetCollection<DirectoryDocument>("directories");
        DirectorySyncs = database.GetCollection<DirectorySyncDocument>("directorySyncs");
        Events = database.GetCollection<EventDocument>("events");
        ScimTokens = database.GetCollection<ScimTokenDocument>("scimTokens");
        LdapAccounts = database.GetCollection<LdapAccountDocument>("ldapAccounts");
        SamlApplications = database.GetCollection<SamlApplicationDocument>("samlApplications");
        SamlCertificates = database.GetCollection<SamlCertificateDocument>("samlCertificates");
        SetupCodes = database.GetCollection<SetupCodeDocument>("setupCodes");
        DataProtectionKeys = database.GetCollection<DataProtectionKeyDocument>("dataProtectionKeys");
    }

    public IMongoDatabase Database { get; }

    public IMongoCollection<IdPUser> Users { get; }

    public IMongoCollection<IdPRole> Roles { get; }

    public IMongoCollection<IdPGroup> Groups { get; }

    public IMongoCollection<IdentityProviderDocument> IdentityProviders { get; }

    public IMongoCollection<DirectoryDocument> Directories { get; }

    public IMongoCollection<DirectorySyncDocument> DirectorySyncs { get; }

    public IMongoCollection<EventDocument> Events { get; }

    public IMongoCollection<ScimTokenDocument> ScimTokens { get; }

    public IMongoCollection<LdapAccountDocument> LdapAccounts { get; }

    public IMongoCollection<SamlApplicationDocument> SamlApplications { get; }

    public IMongoCollection<SamlCertificateDocument> SamlCertificates { get; }

    public IMongoCollection<SetupCodeDocument> SetupCodes { get; }

    public IMongoCollection<DataProtectionKeyDocument> DataProtectionKeys { get; }

    public async Task CreateIndexesAsync(TimeSpan eventsRetention, CancellationToken cancellationToken)
    {
        await Users.Indexes.CreateManyAsync(
        [
            // The Identity stores create the indexes they query by (names, e-mails, logins, passkeys, roles).
            new CreateIndexModel<IdPUser>(Builders<IdPUser>.IndexKeys.Ascending(u => u.Groups)),
            new CreateIndexModel<IdPUser>(Builders<IdPUser>.IndexKeys.Descending(u => u.CreatedAt)),
            new CreateIndexModel<IdPUser>(Builders<IdPUser>.IndexKeys.Ascending(u => u.ExternalId), new CreateIndexOptions { Sparse = true }),
            new CreateIndexModel<IdPUser>(Builders<IdPUser>.IndexKeys.Ascending(u => u.Directory).Ascending(u => u.DirectoryId), new CreateIndexOptions { Sparse = true })
        ], cancellationToken);

        await Groups.Indexes.CreateManyAsync(
        [
            new CreateIndexModel<IdPGroup>(Builders<IdPGroup>.IndexKeys.Ascending(g => g.Name), new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<IdPGroup>(Builders<IdPGroup>.IndexKeys.Ascending(g => g.ExternalId), new CreateIndexOptions { Sparse = true })
        ], cancellationToken);

        await ScimTokens.Indexes.CreateOneAsync(
            new CreateIndexModel<ScimTokenDocument>(Builders<ScimTokenDocument>.IndexKeys.Ascending(t => t.Hash), new CreateIndexOptions { Unique = true }),
            cancellationToken: cancellationToken);

        await SamlApplications.Indexes.CreateOneAsync(
            new CreateIndexModel<SamlApplicationDocument>(Builders<SamlApplicationDocument>.IndexKeys.Ascending(a => a.EntityId), new CreateIndexOptions { Unique = true }),
            cancellationToken: cancellationToken);

        // The TTL index deletes old events; its expiry is changed in place when the retention changes.
        var ttl = new CreateIndexModel<EventDocument>(Builders<EventDocument>.IndexKeys.Ascending(e => e.TimeStamp),
            new CreateIndexOptions { ExpireAfter = eventsRetention, Name = "TimeStamp_ttl" });
        try
        {
            await Events.Indexes.CreateOneAsync(ttl, cancellationToken: cancellationToken);
        }
        catch (MongoCommandException ex) when (ex.CodeName == "IndexOptionsConflict" || ex.Code == 85 || ex.Code == 86)
        {
            await Events.Indexes.DropOneAsync("TimeStamp_ttl", cancellationToken);
            await Events.Indexes.CreateOneAsync(ttl, cancellationToken: cancellationToken);
        }

        await Events.Indexes.CreateManyAsync(
        [
            new CreateIndexModel<EventDocument>(Builders<EventDocument>.IndexKeys.Descending(e => e.TimeStamp).Ascending(e => e.Category)),
            new CreateIndexModel<EventDocument>(Builders<EventDocument>.IndexKeys.Ascending(e => e.SubjectId).Descending(e => e.TimeStamp)),
            new CreateIndexModel<EventDocument>(Builders<EventDocument>.IndexKeys.Ascending(e => e.ClientId).Descending(e => e.TimeStamp))
        ], cancellationToken);
    }
}
