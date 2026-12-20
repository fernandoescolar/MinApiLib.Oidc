// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>A kind of entries, which the host reads from its own store. They are under <c>ou=&lt;name&gt;,&lt;base&gt;</c>.</summary>
public interface ILdapContainer
{
    /// <summary>The name of the container: <c>users</c> is <c>ou=users</c>.</summary>
    string Name { get; }

    /// <summary>The attribute that names the entries: <c>uid</c> is <c>uid=alice,ou=users,...</c>.</summary>
    string NamingAttribute { get; }

    /// <summary>The object classes of every entry. Searches for other classes do not ask the container.</summary>
    IReadOnlyList<string> ObjectClasses { get; }

    /// <summary>
    /// The entries a search may need, each one once. The server checks the filter on them, so it is right to return more;
    /// <see cref="LdapContainerQuery.Alternatives(string[])"/> helps to return fewer. Entries are read as they are sent, so read a big
    /// store in pages. Attributes without values are left out.
    /// </summary>
    /// <param name="query">What the search needs.</param>
    /// <param name="cancellationToken">Cancelled when the client leaves or the time ends.</param>
    IAsyncEnumerable<LdapEntry> FindAsync(LdapContainerQuery query, CancellationToken cancellationToken);
}
