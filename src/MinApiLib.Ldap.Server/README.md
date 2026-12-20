# MinApiLib.Ldap.Server

A read-only LDAPv3 server ([RFC 4511](https://www.rfc-editor.org/rfc/rfc4511)) for .NET hosts, over your own users and
groups. It is for the applications that can only ask an LDAP directory: wikis, NAS, VPNs, mail servers.

It answers simple binds, searches with filters, limits and pages, StartTLS, LDAPS and *Who am I?*. It describes itself in
the root entry and the schema. Every operation that writes gets `unwillingToPerform`. There is no SASL, and no referrals.

## Usage

```csharp
builder.Services.AddLdapServer(options =>
    {
        options.BaseDn = "dc=example,dc=com";
        options.TlsPort = 636;
        options.Certificate = () => certificateContext; // an SslStreamCertificateContext
    })
    .AddContainer<Users>()
    .AddContainer<Groups>()
    .AddAuthenticator<Applications>();
```

The server starts and stops with the host, on its own ports: the addresses of the web server do not change.

### Entries

An `ILdapContainer` is a kind of entries, under `ou=<name>,<base>`. It returns the ones a search may need, and the server
checks the filter, the scope and the attributes:

```csharp
public sealed class Users(MyDatabase db) : ILdapContainer
{
    public string Name => "users";
    public string NamingAttribute => "uid"; // uid=alice,ou=users,dc=example,dc=com
    public IReadOnlyList<string> ObjectClasses { get; } = ["top", "person", "organizationalPerson", "inetOrgPerson"];

    public async IAsyncEnumerable<LdapEntry> FindAsync(LdapContainerQuery query, [EnumeratorCancellation] CancellationToken ct)
    {
        // The names the filter asks for, or null when it needs every user.
        var names = query.Alternatives("uid")?.Select(a => Encoding.UTF8.GetString(a.Value.Span)).ToList();
        await foreach (var user in db.FindUsersAsync(names, ct))
        {
            yield return new LdapEntry(query.Dn(user.Name), [new("objectClass", ObjectClasses), new("uid", user.Name), new("cn", user.FullName)]);
        }
    }
}
```

Return each entry once. `query.Needs("memberOf")` says whether an attribute that is expensive to read is needed.

### Clients

An `ILdapAuthenticator` checks the name and the password of a bind, and answers an `LdapIdentity`. With `OnlyOwnEntry`,
for users, it sees its own entry and nothing else. Without a bind there is only the description of the server.

Override `IsValidAsync` to end the access of the connections that are open when an account is deleted: it is asked before
each search. Limiting the wrong passwords is up to the authenticator; `LdapCredentials.RemoteAddress` helps.

## Options

| Option | Default | Meaning |
|---|---|---|
| `BaseDn` | `dc=example,dc=com` | The name everything is under |
| `Address` | all of them | The address to listen on |
| `Port` | 389 | Starts in clear and changes to TLS with StartTLS. `null` for none |
| `TlsPort` | none | TLS from the start. It needs a `Certificate` |
| `Certificate` | none | Asked on each connection, so it can be renewed without a restart |
| `AllowPasswordsInClear` | `false` | Accepts binds without TLS. Only for a trusted network |
| `MaxPageSize` | 1000 | Entries in a page, and in a search without pages |
| `MaxConnections` | 1000 | Connections at once |
| `MaxMessageLength` | 256 KB | The longest request |
| `IdleTimeout` | 5 minutes | How long a connection can be without requests |
| `SearchTimeout` | 30 seconds | The longest search, or page of one |

An empty password is refused instead of taken as an anonymous bind, so an application that forgets to check it does not
let anybody in.
