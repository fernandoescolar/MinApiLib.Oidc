// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>What the console sends to create or change a directory. A member left out keeps its value; an empty text clears it.</summary>
public sealed record DirectoryBody(string? Alias, string? DisplayName, bool? Enabled, int? Order, string? Host, int? Port,
    [property: JsonConverter(typeof(CamelCaseEnumConverter<LdapSecurity>))] LdapSecurity? Security, string? TrustedCertificates,
    string? BindDn, string? BindPassword, string? BaseDn, string? UserFilter, string? IdAttribute, string? UserNameAttribute, string? EmailAttribute, string? FirstNameAttribute,
    string? LastNameAttribute, string? PhoneNumberAttribute, bool? TrustEmail, Dictionary<string, string>? Attributes, List<DirectoryGroup>? Groups, int? SyncIntervalMinutes)
{
    private const int MaxSyncInterval = 7 * 24 * 60;

    private static readonly string[] ReservedAttributes = [JwtClaimTypes.Role, IdPClaimTypes.Groups, JwtClaimTypes.Subject];

    /// <summary>Copies the body to the directory and checks the result; answers the error, or null.</summary>
    public async Task<IResult?> ApplyAsync(DirectoryDocument directory, DirectoryConnector connector, IIdPDatabase db, CancellationToken cancellationToken)
    {
        var server = (directory.Host, directory.Port, directory.Security, directory.TrustedCertificates);
        Copy(directory);

        if (!string.IsNullOrEmpty(BindPassword))
        {
            directory.BindPassword = connector.ProtectPassword(BindPassword);
        }
        else if (directory.BindDn == null)
        {
            directory.BindPassword = null;
        }
        else if (directory.BindPassword != null && server != (directory.Host, directory.Port, directory.Security, directory.TrustedCertificates))
        {
            // The stored password does not go to another server without somebody who knows it.
            return ApiErrors.Validation("Type the password again: the connection changed.", "bindPassword");
        }

        return Check(directory) is var (field, message) && message != null
            ? ApiErrors.Validation(message, field)
            : await CheckGroupsAsync(directory, db, cancellationToken);
    }

    private void Copy(DirectoryDocument directory)
    {
        directory.DisplayName = DisplayName?.Trim() ?? directory.DisplayName;
        directory.Enabled = Enabled ?? directory.Enabled;
        directory.Order = Order ?? directory.Order;
        directory.Host = Host?.Trim() ?? directory.Host;
        directory.Port = Port ?? directory.Port;
        directory.Security = Security ?? directory.Security;
        directory.TrustedCertificates = Optional(TrustedCertificates, directory.TrustedCertificates);
        directory.BindDn = Optional(BindDn, directory.BindDn);
        directory.BaseDn = BaseDn?.Trim() ?? directory.BaseDn;
        directory.UserFilter = UserFilter?.Trim() ?? directory.UserFilter;
        directory.IdAttribute = IdAttribute?.Trim() ?? directory.IdAttribute;
        directory.UserNameAttribute = UserNameAttribute?.Trim() ?? directory.UserNameAttribute;
        directory.EmailAttribute = Optional(EmailAttribute, directory.EmailAttribute);
        directory.FirstNameAttribute = Optional(FirstNameAttribute, directory.FirstNameAttribute);
        directory.LastNameAttribute = Optional(LastNameAttribute, directory.LastNameAttribute);
        directory.PhoneNumberAttribute = Optional(PhoneNumberAttribute, directory.PhoneNumberAttribute);
        directory.TrustEmail = TrustEmail ?? directory.TrustEmail;
        directory.Attributes = Attributes?.ToDictionary(a => a.Key.Trim(), a => a.Value?.Trim() ?? string.Empty, StringComparer.Ordinal) ?? directory.Attributes;
        directory.Groups = Groups?.Select(g => new DirectoryGroup(g.Dn?.Trim() ?? string.Empty, g.GroupId ?? string.Empty)).Distinct().ToList() ?? directory.Groups;
        directory.SyncIntervalMinutes = SyncIntervalMinutes ?? directory.SyncIntervalMinutes;
        directory.UpdatedAt = DateTime.UtcNow;
    }

    private static (string? Field, string? Message) Check(DirectoryDocument d)
    {
        if (string.IsNullOrEmpty(d.DisplayName))
        {
            return ("displayName", "The name is required.");
        }

        if (string.IsNullOrEmpty(d.Host) || Uri.CheckHostName(d.Host) == UriHostNameType.Unknown)
        {
            return ("host", "The host must be a name or an address, without a scheme or a port.");
        }

        if (d.Port is < 0 or > 65535)
        {
            return ("port", "The port must be between 1 and 65535, or 0 for the usual one.");
        }

        if (!Enum.IsDefined(d.Security))
        {
            return ("security", "The security must be ldaps, startTls or none.");
        }

        try
        {
            DirectoryConnector.ReadCertificates(d.TrustedCertificates);
        }
        catch (CryptographicException)
        {
            return ("trustedCertificates", "The certificates must be in PEM format.");
        }

        if (d.BindDn != null && !DistinguishedName.TryParse(d.BindDn, out _))
        {
            return ("bindDn", "It is not a distinguished name.");
        }

        if (d.BindDn != null && d.BindPassword == null)
        {
            return ("bindPassword", "The password is required.");
        }

        if (string.IsNullOrEmpty(d.BaseDn) || !DistinguishedName.TryParse(d.BaseDn, out _))
        {
            return ("baseDn", "It is not a distinguished name.");
        }

        try
        {
            LdapFilter.Parse(d.UserFilter);
        }
        catch (FormatException ex)
        {
            return ("userFilter", ex.Message);
        }

        if (d.SyncIntervalMinutes is < 0 or > MaxSyncInterval)
        {
            return ("syncIntervalMinutes", $"The interval must be between 0 and {MaxSyncInterval} minutes.");
        }

        return CheckAttributes(d);
    }

    private static (string? Field, string? Message) CheckAttributes(DirectoryDocument d)
    {
        const string Invalid = "It is not the name of an attribute.";
        foreach (var (field, attribute, required) in new[]
        {
            ("idAttribute", d.IdAttribute, true), ("userNameAttribute", d.UserNameAttribute, true), ("emailAttribute", d.EmailAttribute, false),
            ("firstNameAttribute", d.FirstNameAttribute, false), ("lastNameAttribute", d.LastNameAttribute, false), ("phoneNumberAttribute", d.PhoneNumberAttribute, false)
        })
        {
            if (attribute == null ? required : !IsAttribute(attribute))
            {
                return (field, Invalid);
            }
        }

        foreach (var (name, attribute) in d.Attributes)
        {
            if (!IsAttribute(attribute))
            {
                return ("attributes", $"{name}: {Invalid}");
            }

            if (name.Length == 0 || ReservedAttributes.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                return ("attributes", $"'{name}' cannot come from a directory.");
            }
        }

        return (null, null);
    }

    private static async Task<IResult?> CheckGroupsAsync(DirectoryDocument directory, IIdPDatabase db, CancellationToken cancellationToken)
    {
        if (directory.Groups.FirstOrDefault(g => g.Dn.Length == 0 || !DistinguishedName.TryParse(g.Dn, out _)) is { } wrong)
        {
            return ApiErrors.Validation($"'{wrong.Dn}' is not a distinguished name.", "groups");
        }

        var ids = directory.Groups.Select(g => g.GroupId).Distinct().ToList();
        return ids.Count > 0 && await db.Groups.CountAsync(g => ids.Contains(g.Id), cancellationToken) != ids.Count
            ? ApiErrors.Validation("A group does not exist.", "groups")
            : null;
    }

    private static bool IsAttribute(string name) => name.Length > 0 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or ';');

    private static string? Optional(string? value, string? current) => value == null ? current : string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
