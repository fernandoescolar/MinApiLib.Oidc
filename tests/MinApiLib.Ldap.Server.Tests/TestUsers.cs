// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

public sealed class TestUsers(TestDirectory directory) : ILdapContainer
{
    public string Name => "users";

    public string NamingAttribute => "uid";

    public IReadOnlyList<string> ObjectClasses { get; } = ["top", "person", "organizationalPerson", "inetOrgPerson"];

    public async IAsyncEnumerable<LdapEntry> FindAsync(LdapContainerQuery query, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var names = query.Alternatives("uid")?.Select(a => Encoding.UTF8.GetString(a.Value.Span)).ToList();
        foreach (var user in directory.Users.Where(u => names == null || names.Contains(u, StringComparer.OrdinalIgnoreCase)).ToList())
        {
            if (directory.BeforeEntry != null)
            {
                await directory.BeforeEntry(cancellationToken);
            }

            directory.Read++;
            var attributes = new List<LdapAttribute>
            {
                new("objectClass", ObjectClasses), new("uid", user), new("cn", "User  " + user), new("sn", user), new("mail", user.Replace(", ", ".", StringComparison.Ordinal) + "@example.com"),
                new("entryUUID", new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(user)).AsSpan(0, 16)).ToString()), new("createTimestamp", "20260101000000Z")
            };
            if (query.Needs("memberOf"))
            {
                attributes.Add(new("memberOf", directory.Groups.Where(g => g.Value.Contains(user)).Select(g => $"cn={g.Key},ou=groups,{TestServer.BaseDn}")));
            }

            yield return new LdapEntry(query.Dn(user), attributes);
        }
    }
}
