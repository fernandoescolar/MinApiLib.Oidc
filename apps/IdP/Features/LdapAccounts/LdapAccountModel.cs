// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>An account of the LDAP server, without its password.</summary>
public sealed record LdapAccountModel(string Name, string Dn, DateTime CreatedAt, string? CreatedBy, DateTime? ExpiresAt, DateTime? LastUsedAt, bool Expired)
{
    public static LdapAccountModel From(LdapAccountDocument account, LdapNames names)
        => new(account.Name, names.Service(account.Name), account.CreatedAt, account.CreatedBy, account.ExpiresAt, account.LastUsedAt, account.IsExpired);
}
