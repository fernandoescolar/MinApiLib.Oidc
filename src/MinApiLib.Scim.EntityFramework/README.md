# MinApiLib.Scim.EntityFramework

Entity Framework Core for [MinApiLib.Scim](../MinApiLib.Scim/README.md): translates SCIM 2.0 filters and sorts into
LINQ over your own entities, through a map of the attributes a resource supports. It targets `net10.0` and `net11.0`,
and is tested on SQLite and PostgreSQL.

## Usage

Describe each SCIM attribute the clients may filter by, with the property of the entity and how it compares:

```csharp
static readonly ScimQueryFilter<User> Filter = new(new ScimAttributeMap<User>()
    .Identifier("id", u => u.Id)
    .Identifier("externalId", u => u.ExternalId)
    .Text("userName", u => u.UserName, normalized: u => u.NormalizedUserName)
    .Text("emails.value", u => u.Email)
    .Implicit("emails.type")
    .Boolean("active", u => u.Enabled)
    .DateTime("meta.created", u => u.CreatedAt)
    .IdentifierList("groups", u => u.GroupIds));
```

Then, in the provider:

```csharp
public async Task<ScimPage> SearchAsync(ScimContext context, ScimQuery query, CancellationToken ct)
{
    await using var db = await _contexts.CreateDbContextAsync(ct);
    var users = await Filter.ApplyAsync(db.Users.AsNoTracking(), query, ct);
    var total = await users.LongCountAsync(ct);
    var page = await Filter.Sort(users, query, u => u.NormalizedUserName).Skip(query.Skip).Take(query.Count).ToListAsync(ct);
    return new ScimPage(page.Select(ToResource).ToList(), total);
}
```

| Kind | Compares |
|---|---|
| `Text`, `TextList` | Text without regard to case, with every operator. With `normalized`, `eq` uses that property and its index. Otherwise both sides are upper-cased in the database |
| `Identifier`, `IdentifierList` | Text exactly |
| `Boolean` | `true`/`false`, also as the strings `"True"`/`"False"`, with `eq`, `ne` and `pr` |
| `DateTime` | An ISO 8601 date, with `eq`, `ne`, `gt`, `ge`, `lt`, `le` and `pr` |
| `Implicit` | Always true, for sub-attributes every entity has implicitly (`emails.type eq "work"`) |
| `Resolved` | What your delegate returns, for attributes that need a query of their own, such as the members of a group |

A comparison with a list is true when it is true for one of its items. An attribute that is not in the map, or an
operator that does not apply, is a `ScimException` with `invalidFilter`, which the endpoints answer as a 400. `Sort`
rejects an attribute that is not sortable with `invalidValue`.

**SQLite** upper-cases only ASCII letters. Replace its `upper` function when the users' names have others:

```csharp
connection.CreateFunction("upper", (string? text) => text?.ToUpperInvariant(), isDeterministic: true);
```
