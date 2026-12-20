# MinApiLib.Scim.MongoDB

MongoDB for [MinApiLib.Scim](../MinApiLib.Scim/README.md): translates SCIM 2.0 filters and sorts into MongoDB
queries over your own documents, through a map of the attributes a resource supports. It uses the official
[MongoDB C# driver](https://www.mongodb.com/docs/drivers/csharp/) and targets `net10.0` and `net11.0`.

## Usage

Describe each SCIM attribute path the clients may filter by, with the document's field and how it compares:

```csharp
static readonly ScimMongoFilter<UserDocument> Filter = new(new Dictionary<string, ScimAttributeMap<UserDocument>>(StringComparer.OrdinalIgnoreCase)
{
    ["id"] = new("_id", ScimAttributeKind.Identifier),
    ["externalId"] = new("ExternalId", ScimAttributeKind.Identifier),
    ["userName"] = new("UserName", ScimAttributeKind.Text, NormalizedField: "NormalizedUserName"),
    ["emails.value"] = new("Email", ScimAttributeKind.Text),
    ["emails.type"] = new("Email", ScimAttributeKind.Implicit),
    ["active"] = new("Enabled", ScimAttributeKind.Boolean),
    ["meta.created"] = new("CreatedAt", ScimAttributeKind.DateTime),
    ["members"] = new("Members", ScimAttributeKind.Identifier, Resolve: (comparison, ct) => GroupsOfUserAsync(comparison, ct))
});
```

Then, in the provider:

```csharp
public async Task<ScimPage> SearchAsync(ScimContext context, ScimQuery query, CancellationToken ct)
{
    var filter = await Filter.TranslateAsync(query, ct);
    var sort = Filter.Sort(query, defaultField: "NormalizedUserName");
    var total = await _users.CountDocumentsAsync(filter, cancellationToken: ct);
    var page = await _users.Find(filter).Sort(sort).Skip(query.Skip).Limit(query.Count).ToListAsync(ct);
    return new ScimPage(page.Select(ToResource).ToList(), total);
}
```

| Kind | Compares | `eq` | `co`, `sw`, `ew` | `pr` |
|---|---|---|---|---|
| `Text` | A string, without regard to case (SCIM strings are not case-exact by default) | On the `NormalizedField`, upper-cased, when there is one (an indexed lookup); a case-insensitive anchored regex otherwise | A case-insensitive regex | A non-empty string |
| `Identifier` | Exactly | `$eq` | A regex | A non-empty string |
| `Boolean` | `true`/`false`, also as the strings `"True"`/`"False"` | `$eq` | Rejected | `$exists` |
| `DateTime` | An ISO 8601 date, with `gt`, `ge`, `lt`, `le` too | `$eq` | Rejected | `$exists` |
| `Implicit` | Always true, for sub-attributes every document has implicitly (`emails.type eq "work"`) | | | |

A `Resolve` delegate builds the filter for attributes that are not in the document, such as the members of a group
when membership is stored on the users. A value path such as `emails[type eq "work" and value co "x"]` becomes
`emails.type eq "work" and emails.value co "x"`, so both keys go in the map. An attribute that is not in the map, or an
operator that does not apply, is a `ScimException` with `invalidFilter`, which the endpoints answer as a 400.

`Sort` sorts by the mapped field of the query's `sortBy` (the normalized field when there is one), or by the default
field, and rejects an attribute that is not sortable with `invalidValue`.
