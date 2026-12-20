// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>An LDAP server whose users can sign in with their password there.</summary>
public sealed class DirectoryDocument
{
    /// <summary>The alias: letters, digits, <c>-</c> and <c>_</c>. The users keep it, so it does not change.</summary>
    public string Alias { get; set; } = default!;

    public string DisplayName { get; set; } = default!;

    public bool Enabled { get; set; } = true;

    /// <summary>The directories are asked in this order for a user that has never signed in.</summary>
    public int Order { get; set; }

    public string Host { get; set; } = default!;

    /// <summary>The port, or 0 for the usual one.</summary>
    public int Port { get; set; }

    public LdapSecurity Security { get; set; } = LdapSecurity.Ldaps;

    /// <summary>The certificates (PEM) of a private authority, trusted instead of the ones of the system.</summary>
    public string? TrustedCertificates { get; set; }

    /// <summary>The entry that searches the users, or null to search without authenticating.</summary>
    public string? BindDn { get; set; }

    /// <summary>The password of <see cref="BindDn"/>, protected with data protection.</summary>
    public string? BindPassword { get; set; }

    public string BaseDn { get; set; } = default!;

    /// <summary>The entries that are users.</summary>
    public string UserFilter { get; set; } = "(objectClass=inetOrgPerson)";

    /// <summary>The attribute that identifies a user even when everything else changes; <c>objectGUID</c> in Active Directory.</summary>
    public string IdAttribute { get; set; } = "entryUUID";

    public string UserNameAttribute { get; set; } = "uid";

    public string? EmailAttribute { get; set; } = "mail";

    public string? FirstNameAttribute { get; set; } = "givenName";

    public string? LastNameAttribute { get; set; } = "sn";

    public string? PhoneNumberAttribute { get; set; } = "telephoneNumber";

    /// <summary>Whether the e-mails of the directory count as verified.</summary>
    public bool TrustEmail { get; set; } = true;

    /// <summary>Other attributes to copy: the one of the user here, and the one of the directory it comes from.</summary>
    public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.Ordinal);

    /// <summary>The groups of the directory whose members are in a group here.</summary>
    public List<DirectoryGroup> Groups { get; set; } = [];

    /// <summary>How often the users that have signed in are compared with the directory, or 0 for never.</summary>
    public int SyncIntervalMinutes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
