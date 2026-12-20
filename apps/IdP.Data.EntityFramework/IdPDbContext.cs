// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>
/// The tables of the server, of Identity and of the identity provider. Each provider has a context of its own, because
/// the migrations and the functions over JSON depend on it.
/// </summary>
public abstract class IdPDbContext(DbContextOptions options) : DbContext(options)
{
    /// <summary>The type of a text that is not the value of a column.</summary>
    protected static readonly RelationalTypeMapping Text = new StringTypeMapping("text", System.Data.DbType.String);

    public DbSet<IdPUser> Users => Set<IdPUser>();

    public DbSet<IdPRole> Roles => Set<IdPRole>();

    public DbSet<IdPGroup> Groups => Set<IdPGroup>();

    public DbSet<IdentityProviderDocument> IdentityProviders => Set<IdentityProviderDocument>();

    public DbSet<DirectoryDocument> Directories => Set<DirectoryDocument>();

    public DbSet<DirectorySyncDocument> DirectorySyncs => Set<DirectorySyncDocument>();

    public DbSet<EventDocument> Events => Set<EventDocument>();

    public DbSet<ScimTokenDocument> ScimTokens => Set<ScimTokenDocument>();

    public DbSet<LdapAccountDocument> LdapAccounts => Set<LdapAccountDocument>();

    public DbSet<SamlApplicationDocument> SamlApplications => Set<SamlApplicationDocument>();

    public DbSet<SamlCertificateDocument> SamlCertificates => Set<SamlCertificateDocument>();

    public DbSet<SetupCodeDocument> SetupCodes => Set<SetupCodeDocument>();

    public DbSet<DataProtectionKeyDocument> DataProtectionKeys => Set<DataProtectionKeyDocument>();

    /// <summary>The attribute with that name, in a query. The name must be a constant.</summary>
    public static string? Attribute(Dictionary<string, string> attributes, string name)
        => throw new InvalidOperationException("Only for queries.");

    /// <summary>How the provider reads a member of a JSON column.</summary>
    protected abstract SqlExpression ReadJson(SqlExpression json, string name);

    /// <summary>The type of the columns with JSON.</summary>
    protected abstract string JsonColumnType { get; }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureOidcServer();
        modelBuilder.ConfigureOidcIdentity<IdPUser, IdPRole>();

        modelBuilder.Entity<IdPUser>(user =>
        {
            Json(user.Property(u => u.Attributes));
            user.HasIndex(u => u.CreatedAt);
            user.HasIndex(u => u.ExternalId);
            user.HasIndex(u => new { u.Directory, u.DirectoryId });
        });
        modelBuilder.Entity<IdPGroup>(group =>
        {
            group.ToTable("Groups");
            Json(group.Property(g => g.Attributes));
            group.HasIndex(g => g.Name).IsUnique();
            group.HasIndex(g => g.ExternalId);
        });
        modelBuilder.Entity<IdentityProviderDocument>(provider =>
        {
            provider.ToTable("IdentityProviders");
            provider.HasKey(p => p.Alias);
        });
        modelBuilder.Entity<DirectoryDocument>(directory =>
        {
            directory.ToTable("Directories");
            directory.HasKey(d => d.Alias);
            Json(directory.Property(d => d.Attributes));
            Json(directory.Property(d => d.Groups));
        });
        modelBuilder.Entity<DirectorySyncDocument>(sync =>
        {
            sync.ToTable("DirectorySyncs");
            sync.HasKey(s => s.Alias);
        });
        modelBuilder.Entity<ScimTokenDocument>(token =>
        {
            token.ToTable("ScimTokens");
            token.HasIndex(t => t.Hash).IsUnique();
        });
        modelBuilder.Entity<LdapAccountDocument>(account =>
        {
            account.ToTable("LdapAccounts");
            account.HasKey(a => a.Name);
        });
        modelBuilder.Entity<SamlApplicationDocument>(application =>
        {
            application.ToTable("SamlApplications");
            application.HasKey(a => a.ClientId);
            application.HasIndex(a => a.EntityId).IsUnique();
            Json(application.Property(a => a.ConsumerServices));
            Json(application.Property(a => a.Attributes));
        });
        modelBuilder.Entity<SamlCertificateDocument>().ToTable("SamlCertificates");
        modelBuilder.Entity<SetupCodeDocument>().ToTable("SetupCodes");
        modelBuilder.Entity<DataProtectionKeyDocument>().ToTable("DataProtectionKeys");
        modelBuilder.Entity<EventDocument>(audit =>
        {
            audit.ToTable("Events");
            audit.HasIndex(e => e.TimeStamp);
            audit.HasIndex(e => new { e.SubjectId, e.TimeStamp });
            audit.HasIndex(e => new { e.ClientId, e.TimeStamp });
        });

        var attribute = modelBuilder.HasDbFunction(typeof(IdPDbContext).GetMethod(nameof(Attribute))!)
            .HasTranslation(arguments => ReadJson(arguments[0], (string)((SqlConstantExpression)arguments[1]).Value!));
        attribute.HasParameter("attributes").HasStoreType(JsonColumnType);
    }

    private void Json<T>(PropertyBuilder<List<T>> property)
        => property.HasColumnType(JsonColumnType).HasConversion(
            new ValueConverter<List<T>, string>(
                items => JsonSerializer.Serialize(items, JsonSerializerOptions.Default),
                json => JsonSerializer.Deserialize<List<T>>(json, JsonSerializerOptions.Default)!),
            new ValueComparer<List<T>>((a, b) => a!.SequenceEqual(b!), items => items.Count, items => items.ToList()));

    private void Json(PropertyBuilder<Dictionary<string, string>> property)
        => property.HasColumnType(JsonColumnType).HasConversion(
            new ValueConverter<Dictionary<string, string>, string>(
                attributes => JsonSerializer.Serialize(attributes, JsonSerializerOptions.Default),
                json => new Dictionary<string, string>(JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonSerializerOptions.Default)!, StringComparer.Ordinal)),
            new ValueComparer<Dictionary<string, string>>(
                (a, b) => a!.Count == b!.Count && !a.Except(b).Any(),
                attributes => attributes.Count,
                attributes => new Dictionary<string, string>(attributes, StringComparer.Ordinal)));
}
