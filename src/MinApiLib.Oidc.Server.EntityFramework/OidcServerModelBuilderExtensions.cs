// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// Adds the tables of the server to a model.
/// </summary>
public static class OidcServerModelBuilderExtensions
{
    /// <summary>
    /// Maps the clients, resources, trusted issuers, grants, device codes and signing keys. Call it from
    /// <c>OnModelCreating</c> of your own context, whose migrations then create the tables.
    /// </summary>
    /// <param name="model">The model builder.</param>
    /// <param name="tablePrefix">A prefix for the table names, for databases shared with other applications.</param>
    public static ModelBuilder ConfigureOidcServer(this ModelBuilder model, string tablePrefix = "")
    {
        ArgumentNullException.ThrowIfNull(model);

        model.Entity<ClientEntity>(client =>
        {
            client.ToTable(tablePrefix + "Clients");
            client.HasKey(c => c.ClientId);
            client.Property(c => c.ClientId).HasMaxLength(200);
        });
        model.Entity<IdentityResourceEntity>(resource =>
        {
            resource.ToTable(tablePrefix + "IdentityResources");
            resource.HasKey(r => r.Name);
            resource.Property(r => r.Name).HasMaxLength(200);
        });
        model.Entity<ApiScopeEntity>(scope =>
        {
            scope.ToTable(tablePrefix + "ApiScopes");
            scope.HasKey(s => s.Name);
            scope.Property(s => s.Name).HasMaxLength(200);
        });
        model.Entity<ApiResourceEntity>(resource =>
        {
            resource.ToTable(tablePrefix + "ApiResources");
            resource.HasKey(r => r.Name);
            resource.Property(r => r.Name).HasMaxLength(200);
        });
        model.Entity<TrustedIssuerEntity>(issuer =>
        {
            issuer.ToTable(tablePrefix + "TrustedIssuers");
            issuer.HasKey(i => i.Issuer);
            issuer.Property(i => i.Issuer).HasMaxLength(400);
        });
        model.Entity<PersistedGrantEntity>(grant =>
        {
            grant.ToTable(tablePrefix + "PersistedGrants");
            grant.HasKey(g => g.Id);
            grant.Property(g => g.Id).HasMaxLength(200);
            grant.HasIndex(g => new { g.SubjectId, g.ClientId, g.Type });
            grant.HasIndex(g => new { g.SubjectId, g.SessionId, g.Type });
            grant.HasIndex(g => g.Expiration);
        });
        model.Entity<DeviceFlowEntity>(device =>
        {
            device.ToTable(tablePrefix + "DeviceCodes");
            device.HasKey(d => d.Id);
            device.Property(d => d.Id).HasMaxLength(200);
            device.HasIndex(d => d.UserCode).IsUnique();
            device.HasIndex(d => d.Expiration);
        });
        model.Entity<SigningKeyEntity>(key =>
        {
            key.ToTable(tablePrefix + "SigningKeys");
            key.HasKey(k => k.Id);
        });

        foreach (var type in new[] { typeof(PersistedGrantEntity), typeof(DeviceFlowEntity), typeof(SigningKeyEntity) })
        {
            UtcConversion.Apply(model.Entity(type).Metadata);
        }

        return model;
    }
}
