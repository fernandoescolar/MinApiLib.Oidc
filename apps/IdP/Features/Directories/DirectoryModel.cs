// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>A directory as the console shows it, without its password.</summary>
public sealed record DirectoryModel(string Alias, string DisplayName, bool Enabled, int Order, string Host, int Port,
    [property: JsonConverter(typeof(CamelCaseEnumConverter<LdapSecurity>))] LdapSecurity Security, string? TrustedCertificates,
    string? BindDn, bool HasBindPassword, string BaseDn, string UserFilter, string IdAttribute, string UserNameAttribute, string? EmailAttribute, string? FirstNameAttribute,
    string? LastNameAttribute, string? PhoneNumberAttribute, bool TrustEmail, IReadOnlyDictionary<string, string> Attributes, IReadOnlyList<DirectoryGroup> Groups,
    int SyncIntervalMinutes, DateTime CreatedAt, DateTime UpdatedAt, long Users, DirectorySyncModel? LastSync)
{
    public static async Task<DirectoryModel> FromAsync(DirectoryDocument d, IIdPDatabase db, CancellationToken cancellationToken)
    {
        var alias = d.Alias;
        var sync = await db.DirectorySyncs.FindAsync(s => s.Alias == alias, cancellationToken);
        return new(d.Alias, d.DisplayName, d.Enabled, d.Order, d.Host, d.Port, d.Security, d.TrustedCertificates, d.BindDn, d.BindPassword != null, d.BaseDn, d.UserFilter,
            d.IdAttribute, d.UserNameAttribute, d.EmailAttribute, d.FirstNameAttribute, d.LastNameAttribute, d.PhoneNumberAttribute, d.TrustEmail, d.Attributes, d.Groups,
            d.SyncIntervalMinutes, d.CreatedAt, d.UpdatedAt, await db.Users.CountAsync(u => u.Directory == alias, cancellationToken), sync == null ? null : DirectorySyncModel.From(sync));
    }
}
