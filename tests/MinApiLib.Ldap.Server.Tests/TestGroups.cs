// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

public sealed class TestGroups(TestDirectory directory) : ILdapContainer
{
    public string Name => "groups";

    public string NamingAttribute => "cn";

    public IReadOnlyList<string> ObjectClasses { get; } = ["top", "groupOfNames"];

    public async IAsyncEnumerable<LdapEntry> FindAsync(LdapContainerQuery query, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        foreach (var (name, members) in directory.Groups)
        {
            directory.Read++;
            yield return new LdapEntry(query.Dn(name), [new("objectClass", ObjectClasses), new("cn", name), new("member", members.Select(m => $"uid={m},ou=users,{TestServer.BaseDn}"))]);
        }
    }
}
