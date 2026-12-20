// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Ldap;

/// <summary>The groups, as <c>groupOfNames</c>.</summary>
public sealed class LdapGroups(IIdPDatabase db, UserManager<IdPUser> users, LdapNames names) : ILdapContainer
{
    public string Name => LdapNames.Groups;

    public string NamingAttribute => LdapNames.GroupAttribute;

    public IReadOnlyList<string> ObjectClasses { get; } = ["top", "groupOfNames"];

    public async IAsyncEnumerable<LdapEntry> FindAsync(LdapContainerQuery query, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // There are few groups. What can be long is their members.
        var groups = await db.Groups.ListAsync(all => all.OrderBy(g => g.Name), cancellationToken);
        if (query.Alternatives("cn", "member", "entryUUID") is { } alternatives)
        {
            var values = alternatives.ToLookup(a => a.Attribute, a => Encoding.UTF8.GetString(a.Value.Span).Trim(), StringComparer.OrdinalIgnoreCase);
            var wanted = new HashSet<string>(StringComparer.Ordinal);
            foreach (var userName in values["member"].Select(v => DistinguishedName.TryParse(v, out var dn) ? names.UserOf(dn) : null).OfType<string>())
            {
                wanted.UnionWith((await users.FindByNameAsync(userName))?.Groups ?? []);
            }

            wanted.UnionWith(values["entryUUID"].Select(v => Guid.TryParse(v, out var id) ? id.ToString("N") : v));
            groups.RemoveAll(g => !wanted.Contains(g.Id) && !values["cn"].Contains(g.Name, StringComparer.OrdinalIgnoreCase));
        }

        foreach (var group in groups)
        {
            var attributes = new List<LdapAttribute>
            {
                new("objectClass", ObjectClasses),
                new("cn", group.Name),
                new("createTimestamp", LdapTime.Format(group.CreatedAt)),
                new("modifyTimestamp", LdapTime.Format(group.UpdatedAt ?? group.CreatedAt))
            };
            if (!string.IsNullOrWhiteSpace(group.Description))
            {
                attributes.Add(new("description", group.Description));
            }

            if (Guid.TryParse(group.Id, out var uuid))
            {
                attributes.Add(new("entryUUID", uuid.ToString()));
            }

            if (query.Needs("member"))
            {
                var id = group.Id;
                var members = await db.Users.ListAsync(all => all.Where(u => u.Enabled && u.Groups.Contains(id)).OrderBy(u => u.UserName).Select(u => u.UserName), cancellationToken);
                attributes.Add(new("member", members.Select(names.User)));
            }

            yield return new LdapEntry(query.Dn(group.Name), attributes);
        }
    }
}
