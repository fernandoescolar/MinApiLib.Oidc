// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.MongoDB;

/// <summary>The documents the first versions wrote still load.</summary>
public sealed class StoredDocumentTests(IdPFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private global::MongoDB.Driver.IMongoDatabase Mongo => new global::MongoDB.Driver.MongoClient(fixture.ConnectionString).GetDatabase(fixture.Database);

    [Fact]
    public async Task An_event_with_its_details_as_a_document()
    {
        var subject = Guid.NewGuid().ToString("N");
        var id = global::MongoDB.Bson.ObjectId.GenerateNewId();
        await Mongo.GetCollection<global::MongoDB.Bson.BsonDocument>("events").InsertOneAsync(
            global::MongoDB.Bson.BsonDocument.Parse($$"""
            { "_id": { "$oid": "{{id}}" }, "Category": "Authentication", "Name": "User Login Success", "EventType": "Success", "EventId": 1000,
              "TimeStamp": { "$date": "2026-01-02T03:04:05Z" }, "SubjectId": "{{subject}}", "Details": { "Username": "alice", "Id": 1000, "Nested": { "a": [1, true, null] } }, "Old": 1 }
            """), cancellationToken: Ct);

        var stored = await fixture.Db.Events.FindAsync(e => e.SubjectId == subject, Ct);

        Assert.NotNull(stored);
        Assert.Equal(id.ToString(), stored.Id);
        var details = JsonElement.Parse(stored.Details);
        Assert.Equal("alice", details.GetProperty("Username").GetString());
        Assert.Equal(1000, details.GetProperty("Id").GetInt32());
        Assert.Equal(3, details.GetProperty("Nested").GetProperty("a").GetArrayLength());
    }

    [Fact]
    public async Task New_events_keep_the_format()
    {
        var subject = Guid.NewGuid().ToString("N");
        await fixture.Db.Events.InsertAsync(
            new EventDocument { Category = "Test", Name = "Test", EventType = "Information", TimeStamp = DateTime.UtcNow, SubjectId = subject, Details = """{"Username":"bob"}""" }, Ct);

        using var cursor = await Mongo.GetCollection<global::MongoDB.Bson.BsonDocument>("events").FindAsync<global::MongoDB.Bson.BsonDocument>(
            new global::MongoDB.Bson.BsonDocument("SubjectId", subject), cancellationToken: Ct);
        Assert.True(await cursor.MoveNextAsync(Ct));
        var raw = Assert.Single(cursor.Current);
        Assert.True(raw["_id"].IsObjectId);
        Assert.Equal("bob", raw["Details"]["Username"].AsString);
    }

    [Fact]
    public async Task An_identity_provider_with_its_alias_as_the_id()
    {
        var alias = "old" + Guid.NewGuid().ToString("N")[..8];
        await Mongo.GetCollection<global::MongoDB.Bson.BsonDocument>("identityProviders").InsertOneAsync(
            global::MongoDB.Bson.BsonDocument.Parse($$"""{ "_id": "{{alias}}", "DisplayName": "Old", "Enabled": false, "Authority": "https://old.example", "ClientId": "x" }"""), cancellationToken: Ct);

        Assert.Equal("Old", (await fixture.Db.IdentityProviders.FindAsync(p => p.Alias == alias, Ct))?.DisplayName);
    }
}
