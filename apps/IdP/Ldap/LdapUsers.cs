// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Ldap;

/// <summary>The enabled users, as <c>inetOrgPerson</c>.</summary>
public sealed class LdapUsers(IIdPDatabase db, UserManager<IdPUser> users, LdapNames names) : ILdapContainer
{
    private const int PageSize = 200;

    /// <summary>The attributes of a user that have one in LDAP, with the keys that SCIM and the directories give them.</summary>
    private static readonly (string Ldap, string Key)[] Attributes =
    [
        ("title", "title"), ("departmentNumber", "department"), ("employeeNumber", "employeeNumber"), ("preferredLanguage", "preferredLanguage")
    ];

    public string Name => LdapNames.Users;

    public string NamingAttribute => LdapNames.UserAttribute;

    public IReadOnlyList<string> ObjectClasses { get; } = ["top", "person", "organizationalPerson", "inetOrgPerson"];

    public async IAsyncEnumerable<LdapEntry> FindAsync(LdapContainerQuery query, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var needsGroups = query.Needs("memberOf");
        var groups = needsGroups
            ? (await db.Groups.ListAsync(all => all.Select(g => new { g.Id, g.Name }), cancellationToken)).ToDictionary(g => g.Id, g => g.Name)
            : [];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var filter in Filters(query, groups))
        {
            await foreach (var user in ListAsync(filter, cancellationToken))
            {
                if (seen.Add(user.Id))
                {
                    yield return ToEntry(user, query, needsGroups ? groups : null);
                }
            }
        }
    }

    private List<Expression<Func<IdPUser, bool>>> Filters(LdapContainerQuery query, Dictionary<string, string> groups)
    {
        if (query.Alternatives("uid", "mail", "entryUUID", "memberOf") is not { } alternatives)
        {
            return [u => u.Enabled];
        }

        var values = alternatives.ToLookup(a => a.Attribute, a => Encoding.UTF8.GetString(a.Value.Span).Trim(), StringComparer.OrdinalIgnoreCase);
        var userNames = values["uid"].Select(v => users.NormalizeName(v)!).ToList();
        var emails = values["mail"].Select(v => users.NormalizeEmail(v)!).ToList();
        var ids = values["entryUUID"].Select(v => Guid.TryParse(v, out var id) ? id.ToString("N") : v).ToList();
        var filters = new List<Expression<Func<IdPUser, bool>>>();
        if (userNames.Count + emails.Count + ids.Count > 0)
        {
            filters.Add(u => u.Enabled && (userNames.Contains(u.NormalizedUserName) || emails.Contains(u.NormalizedEmail!) || ids.Contains(u.Id)));
        }

        foreach (var name in values["memberOf"].Select(v => DistinguishedName.TryParse(v, out var dn) ? names.GroupOf(dn) : null).OfType<string>())
        {
            foreach (var id in groups.Where(g => g.Value.Equals(name, StringComparison.OrdinalIgnoreCase)).Select(g => g.Key))
            {
                filters.Add(u => u.Enabled && u.Groups.Contains(id));
            }
        }

        return filters;
    }

    // In pages by id: the users that appear or leave in between do not move the others.
    private async IAsyncEnumerable<IdPUser> ListAsync(Expression<Func<IdPUser, bool>> filter, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var last = string.Empty;
        while (true)
        {
            var after = last;
            var page = await db.Users.ListAsync(all => all.Where(filter).Where(u => string.Compare(u.Id, after) > 0).OrderBy(u => u.Id).Take(PageSize), cancellationToken);
            foreach (var user in page)
            {
                yield return user;
            }

            if (page.Count < PageSize)
            {
                yield break;
            }

            last = page[^1].Id;
        }
    }

    private LdapEntry ToEntry(IdPUser user, LdapContainerQuery query, Dictionary<string, string>? groups)
    {
        var attributes = new List<LdapAttribute>
        {
            new("objectClass", ObjectClasses),
            new("uid", user.UserName),
            new("cn", user.DisplayName),
            new("displayName", user.DisplayName),
            // A person must have one.
            new("sn", string.IsNullOrWhiteSpace(user.LastName) ? user.UserName : user.LastName),
            new("createTimestamp", LdapTime.Format(user.CreatedAt)),
            new("modifyTimestamp", LdapTime.Format(user.UpdatedAt))
        };
        Add("givenName", user.FirstName);
        // LDAP cannot say that an address is not verified, and applications know people by it: anybody can register with the
        // address of somebody else.
        Add("mail", user.EmailConfirmed ? user.Email : null);
        Add("telephoneNumber", user.PhoneNumber);
        Add("entryUUID", Guid.TryParse(user.Id, out var id) ? id.ToString() : null);
        foreach (var (ldap, key) in Attributes)
        {
            Add(ldap, user.Attributes.GetValueOrDefault(key));
        }

        if (groups != null)
        {
            attributes.Add(new("memberOf", user.Groups.Where(groups.ContainsKey).Select(g => names.Group(groups[g]))));
        }

        return new LdapEntry(query.Dn(user.UserName), attributes);

        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                attributes.Add(new(name, value));
            }
        }
    }
}
