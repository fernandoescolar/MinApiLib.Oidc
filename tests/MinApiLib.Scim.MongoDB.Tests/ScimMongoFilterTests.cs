// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.MongoDB.Tests;

/// <summary>Renders the translated filters to BSON, so no database is needed.</summary>
public class ScimMongoFilterTests
{
    private sealed class UserDocument
    {
        public string Id { get; set; } = default!;

        public string UserName { get; set; } = default!;

        public string NormalizedUserName { get; set; } = default!;

        public string? Email { get; set; }

        public string? ExternalId { get; set; }

        public bool Enabled { get; set; }

        public DateTime CreatedAt { get; set; }

        public List<string> Groups { get; set; } = [];
    }

    private static readonly ScimMongoFilter<UserDocument> Translator = new(new Dictionary<string, ScimAttributeMap<UserDocument>>(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = new("_id", ScimAttributeKind.Identifier),
        ["externalId"] = new("ExternalId", ScimAttributeKind.Identifier),
        ["userName"] = new("UserName", ScimAttributeKind.Text, "NormalizedUserName"),
        ["emails"] = new("Email", ScimAttributeKind.Text),
        ["emails.value"] = new("Email", ScimAttributeKind.Text),
        ["emails.type"] = new("Email", ScimAttributeKind.Implicit),
        ["active"] = new("Enabled", ScimAttributeKind.Boolean),
        ["meta.created"] = new("CreatedAt", ScimAttributeKind.DateTime),
        ["groups"] = new("Groups", ScimAttributeKind.Identifier),
        ["members"] = new("Groups", ScimAttributeKind.Identifier, Resolve: (comparison, _) => Task.FromResult(Builders<UserDocument>.Filter.Eq("Resolved", comparison.Value!.ToString())))
    });

    private static async Task<BsonDocument> Render(string filter)
    {
        var definition = await Translator.TranslateAsync(ScimFilter.Parse(filter), TestContext.Current.CancellationToken);
        var serializer = BsonSerializer.LookupSerializer<UserDocument>();
        return definition.Render(new RenderArgs<UserDocument>(serializer, BsonSerializer.SerializerRegistry));
    }

    [Theory]
    [InlineData("userName eq \"BJensen\"", """{ "NormalizedUserName" : "BJENSEN" }""")]
    [InlineData("userName ne \"BJensen\"", """{ "NormalizedUserName" : { "$ne" : "BJENSEN" } }""")]
    [InlineData("externalId eq \"abc\"", """{ "ExternalId" : "abc" }""")]
    [InlineData("id eq \"1\"", """{ "_id" : "1" }""")]
    [InlineData("emails eq \"a@b.c\"", """{ "Email" : /^a@b\.c$/i }""")]
    [InlineData("emails.value co \"example\"", """{ "Email" : /example/i }""")]
    [InlineData("userName sw \"J\"", """{ "UserName" : /^J/i }""")]
    [InlineData("userName ew \"n\"", """{ "UserName" : /n$/i }""")]
    [InlineData("active eq true", """{ "Enabled" : true }""")]
    [InlineData("active eq \"False\"", """{ "Enabled" : false }""")]
    [InlineData("active pr", """{ "Enabled" : { "$exists" : true } }""")]
    [InlineData("emails pr", """{ "Email" : { "$type" : 2, "$ne" : "" } }""")]
    [InlineData("meta.created gt \"2024-01-02T03:04:05Z\"", """{ "CreatedAt" : { "$gt" : ISODate("2024-01-02T03:04:05Z") } }""")]
    [InlineData("groups eq \"g1\"", """{ "Groups" : "g1" }""")]
    [InlineData("members eq \"u1\"", """{ "Resolved" : "u1" }""")]
    [InlineData("emails[type eq \"work\" and value co \"x\"]", """{ "Email" : /x/i }""")]
    [InlineData("userName eq \"a\" and active eq true", """{ "NormalizedUserName" : "A", "Enabled" : true }""")]
    [InlineData("userName eq \"a\" or externalId eq \"b\"", """{ "$or" : [{ "NormalizedUserName" : "A" }, { "ExternalId" : "b" }] }""")]
    [InlineData("not (active eq true)", """{ "Enabled" : { "$ne" : true } }""")]
    public async Task Translates_filters_to_mongodb(string filter, string expected)
    {
        Assert.Equal(BsonDocument.Parse(expected), await Render(filter));
    }

    [Theory]
    [InlineData("title eq \"x\"")]
    [InlineData("active co \"tr\"")]
    [InlineData("active eq \"maybe\"")]
    [InlineData("meta.created gt \"yesterday\"")]
    public async Task Rejects_unknown_attributes_and_operators_that_do_not_apply(string filter)
    {
        var error = await Assert.ThrowsAsync<ScimException>(() => Render(filter));
        Assert.Equal(400, error.Status);
        Assert.Equal(ScimTypes.InvalidFilter, error.ScimType);
    }

    [Fact]
    public void Sorts_by_the_mapped_field_or_rejects_the_attribute()
    {
        var serializer = BsonSerializer.LookupSerializer<UserDocument>();
        var args = new RenderArgs<UserDocument>(serializer, BsonSerializer.SerializerRegistry);

        var byUserName = Translator.Sort(new ScimQuery(null, 1, 10, "userName", Descending: true, ScimAttributeSelection.All), "Id");
        Assert.Equal(BsonDocument.Parse("""{ "NormalizedUserName" : -1 }"""), byUserName.Render(args));

        var byDefault = Translator.Sort(new ScimQuery(null, 1, 10, null, false, ScimAttributeSelection.All), "Id");
        Assert.Equal(BsonDocument.Parse("""{ "_id" : 1 }"""), byDefault.Render(args));

        Assert.Null(Translator.SortField("emails.type"));
        var error = Assert.Throws<ScimException>(() => Translator.Sort(new ScimQuery(null, 1, 10, "title", false, ScimAttributeSelection.All), "Id"));
        Assert.Equal(ScimTypes.InvalidValue, error.ScimType);
    }
}
