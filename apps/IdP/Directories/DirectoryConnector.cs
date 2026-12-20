// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Directories;

/// <summary>Talks to the directories: the searches for users and their groups, with the attributes each one is configured with.</summary>
public sealed class DirectoryConnector(IDataProtectionProvider dataProtection)
{
    private const string ActiveDirectoryId = "objectGUID";

    private readonly IDataProtector _passwords = dataProtection.CreateProtector("IdP.Directories.BindPassword");

    public string ProtectPassword(string password) => _passwords.Protect(password);

    /// <summary>Connects, and authenticates with the entry that searches when there is one.</summary>
    /// <exception cref="LdapException">It could not.</exception>
    public async Task<LdapClient> ConnectAsync(DirectoryDocument directory, CancellationToken cancellationToken)
    {
        string? password = null;
        if (directory.BindDn != null)
        {
            try
            {
                password = directory.BindPassword == null ? null : _passwords.Unprotect(directory.BindPassword);
            }
            catch (CryptographicException ex)
            {
                throw new LdapException(LdapResultCode.Other, "The stored password cannot be read. Type it again.", ex);
            }

            if (string.IsNullOrEmpty(password))
            {
                throw new LdapException(LdapResultCode.InappropriateAuthentication, "The entry that searches has no password.");
            }
        }

        var client = await LdapClient.ConnectAsync(new LdapClientOptions
        {
            Host = directory.Host,
            Port = directory.Port,
            Security = directory.Security,
            TrustedCertificates = ReadCertificates(directory.TrustedCertificates),
            Timeout = TimeSpan.FromSeconds(10)
        }, cancellationToken);
        if (password != null)
        {
            try
            {
                await client.BindAsync(directory.BindDn!, password, cancellationToken);
            }
            catch
            {
                await client.DisposeAsync();
                throw;
            }
        }

        return client;
    }

    /// <summary>The certificates in a PEM text, or null without one.</summary>
    /// <exception cref="CryptographicException">It has something else.</exception>
    public static X509Certificate2Collection? ReadCertificates(string? pem)
    {
        if (string.IsNullOrWhiteSpace(pem))
        {
            return null;
        }

        var certificates = new X509Certificate2Collection();
        certificates.ImportFromPem(pem);
        return certificates.Count > 0 ? certificates : throw new CryptographicException("There are no certificates.");
    }

    /// <summary>The user with that name, or with that e-mail; null when there is none, or more than one.</summary>
    public static Task<LdapEntry?> FindByNameAsync(LdapClient client, DirectoryDocument directory, string name, CancellationToken cancellationToken)
    {
        LdapFilter filter = new LdapEqualFilter(directory.UserNameAttribute, name);
        if (name.Contains('@') && directory.EmailAttribute != null)
        {
            filter = new LdapOrFilter([filter, new LdapEqualFilter(directory.EmailAttribute, name)]);
        }

        return FindAsync(client, directory, filter, cancellationToken);
    }

    /// <summary>The user with that identifier, whatever its name and place are now.</summary>
    public static Task<LdapEntry?> FindByIdAsync(LdapClient client, DirectoryDocument directory, string id, CancellationToken cancellationToken)
        => FindAsync(client, directory, IdFilter(directory.IdAttribute, id), cancellationToken);

    /// <summary>Every user of the directory.</summary>
    public static IAsyncEnumerable<LdapEntry> ListAsync(LdapClient client, DirectoryDocument directory, CancellationToken cancellationToken)
        => client.SearchAsync(Search(directory, LdapFilter.Parse(directory.UserFilter)), cancellationToken);

    /// <summary>The identifier of a user, or null when the entry does not have it.</summary>
    public static string? IdOf(DirectoryDocument directory, LdapEntry entry)
    {
        if (!IsBinary(directory.IdAttribute))
        {
            return entry.Text(directory.IdAttribute);
        }

        return entry.Find(directory.IdAttribute)?.Values is [{ Length: 16 } value, ..] ? new Guid(value.Span).ToString() : null;
    }

    public static LdapFilter IdFilter(string attribute, string id)
        => IsBinary(attribute) && Guid.TryParse(id, out var guid) ? new LdapEqualFilter(attribute, guid.ToByteArray()) : new LdapEqualFilter(attribute, id);

    /// <summary>The ids of the groups here that the groups of the directory give to a user.</summary>
    public static async Task<IReadOnlyList<string>> GroupsOfAsync(LdapClient client, DirectoryDocument directory, LdapEntry entry, CancellationToken cancellationToken)
    {
        // The three ways a group lists its members.
        var isMember = new LdapOrFilter(
        [
            new LdapEqualFilter("member", entry.Dn),
            new LdapEqualFilter("uniqueMember", entry.Dn),
            new LdapEqualFilter("memberUid", entry.Text(directory.UserNameAttribute) ?? entry.Dn)
        ]);
        var groups = new List<string>();
        foreach (var group in directory.Groups)
        {
            var search = new LdapSearch(group.Dn, isMember) { Scope = LdapScope.BaseObject, Attributes = ["objectClass"], PageSize = 0 };
            try
            {
                await foreach (var _ in client.SearchAsync(search, cancellationToken))
                {
                    groups.Add(group.GroupId);
                }
            }
            catch (LdapException ex) when (ex.ResultCode == LdapResultCode.NoSuchObject)
            {
                // The group was deleted, so it has no members.
            }
        }

        return groups.Distinct().ToList();
    }

    private static async Task<LdapEntry?> FindAsync(LdapClient client, DirectoryDocument directory, LdapFilter filter, CancellationToken cancellationToken)
    {
        LdapEntry? found = null;
        var search = Search(directory, new LdapAndFilter([LdapFilter.Parse(directory.UserFilter), filter])) with { SizeLimit = 2, PageSize = 0 };
        await foreach (var entry in client.SearchAsync(search, cancellationToken))
        {
            if (found != null)
            {
                return null;
            }

            found = entry;
        }

        return found;
    }

    private static LdapSearch Search(DirectoryDocument directory, LdapFilter filter)
        => new(directory.BaseDn, filter)
        {
            Attributes = new[]
                {
                    directory.IdAttribute, directory.UserNameAttribute, directory.EmailAttribute, directory.FirstNameAttribute, directory.LastNameAttribute,
                    directory.PhoneNumberAttribute
                }
                .Concat(directory.Attributes.Values)
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
        };

    private static bool IsBinary(string attribute) => attribute.Equals(ActiveDirectoryId, StringComparison.OrdinalIgnoreCase);
}
