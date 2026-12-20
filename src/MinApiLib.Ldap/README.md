# MinApiLib.Ldap

A managed LDAPv3 client ([RFC 4511](https://www.rfc-editor.org/rfc/rfc4511)) for `net10.0` and `net11.0`. It needs no
native library, so it runs the same on Linux, Windows, macOS and Alpine containers. `System.DirectoryServices.Protocols`
needs `libldap` outside Windows.

It does what an application needs to sign in and read users: simple bind, search with pages, StartTLS and LDAPS. It does
not write, follow referrals or authenticate with SASL or Kerberos.

## Usage

```csharp
await using var client = await LdapClient.ConnectAsync(new LdapClientOptions { Host = "ldap.example.com" });
await client.BindAsync("cn=app,ou=services,dc=example,dc=com", password);

var search = new LdapSearch("ou=people,dc=example,dc=com", new LdapEqualFilter("uid", userName))
{
    Attributes = ["entryUUID", "cn", "mail"]
};
await foreach (var entry in client.SearchAsync(search))
{
    Console.WriteLine($"{entry.Dn}: {entry.Text("mail")}");
}
```

| Option | Default | Meaning |
|---|---|---|
| `Host`, `Port` | 636 with LDAPS, 389 otherwise | The server |
| `Security` | `Ldaps` | `Ldaps`, `StartTls` or `None`. Without TLS, passwords travel in clear |
| `TrustedCertificates` | the ones of the system | The authority of a server with a private certificate. The name is always checked |
| `Timeout` | 15 seconds | To connect, and for each answer |
| `MaxMessageLength` | 10 MB | The longest answer to accept |

A client does one operation at a time. Errors are an `LdapException` with the `ResultCode` of the server, or
`ServerDown` and `Timeout` from the client.

## Filters and names

Build the filters with their nodes (`LdapEqualFilter`, `LdapAndFilter`, ...), which need no escapes. To write one as
text, escape each value with `LdapFilter.Escape`, or whoever types it can change the filter. The same goes for
`DistinguishedName.Escape` in a name:

```csharp
var filter = LdapFilter.Parse($"(&(objectClass=person)(mail={LdapFilter.Escape(email)}))");
```

`DistinguishedName` compares names as a directory does: case, spaces and the way to escape a character do not matter.

## Checking a password

Search for the user with a service account, and bind with the name found and the password. `BindAsync` refuses an empty
password: a server takes it as an anonymous bind and answers that it is right.

## The protocol

`MinApiLib.Ldap.Protocol` has the messages and `LdapCodec`, which reads and writes them.
[MinApiLib.Ldap.Server](../MinApiLib.Ldap.Server/README.md) is a read-only server on them.
