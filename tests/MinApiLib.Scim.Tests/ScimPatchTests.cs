// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests;

public class ScimPatchTests
{
    private static JsonObject User() => JsonNode.Parse("""
        {
          "schemas": ["urn:ietf:params:scim:schemas:core:2.0:User"],
          "id": "1",
          "userName": "bjensen",
          "name": { "givenName": "Barbara", "familyName": "Jensen" },
          "active": true,
          "emails": [{ "value": "bjensen@example.com", "type": "work", "primary": true }],
          "members": [{ "value": "a" }, { "value": "b" }]
        }
        """)!.AsObject();

    private static JsonObject Patch(string operations)
        => JsonNode.Parse("{\"schemas\":[\"urn:ietf:params:scim:api:messages:2.0:PatchOp\"],\"Operations\":" + operations + "}")!.AsObject();

    [Fact]
    public void Replaces_adds_and_removes_simple_attributes()
    {
        var user = User();
        ScimPatch.Apply(user, Patch("""
            [
            { "op": "replace", "path": "userName", "value": "babs" },
            { "op": "add", "path": "title", "value": "Tour Guide" },
            { "op": "remove", "path": "active" },
            { "op": "replace", "path": "name.familyName", "value": "Smith" },
            { "op": "remove", "path": "name.givenName" }
            ]
            """), ScimConstants.Schemas.User);

        Assert.Equal("babs", user["userName"]!.GetValue<string>());
        Assert.Equal("Tour Guide", user["title"]!.GetValue<string>());
        Assert.Null(user["active"]);
        Assert.Equal("Smith", user["name"]!["familyName"]!.GetValue<string>());
        Assert.Null(user["name"]!["givenName"]);
    }

    [Fact]
    public void A_value_without_path_sets_each_attribute_including_dotted_and_urn_keys()
    {
        var user = User();
        ScimPatch.Apply(user, Patch("""
            [
            { "op": "Replace", "value": {
                "active": "False",
                "name.givenName": "Babs",
                "urn:ietf:params:scim:schemas:extension:enterprise:2.0:User:department": "Tour Operations",
                "urn:ietf:params:scim:schemas:extension:enterprise:2.0:User": { "costCenter": "4130" }
            } }
            ]
            """), ScimConstants.Schemas.User);

        Assert.Equal("False", user["active"]!.GetValue<string>());
        Assert.Equal("Babs", user["name"]!["givenName"]!.GetValue<string>());
        var enterprise = user[ScimConstants.Schemas.EnterpriseUser]!.AsObject();
        Assert.Equal("Tour Operations", enterprise["department"]!.GetValue<string>());
        Assert.Equal("4130", enterprise["costCenter"]!.GetValue<string>());
        Assert.Contains(ScimConstants.Schemas.EnterpriseUser, user["schemas"]!.AsArray().Select(s => s!.GetValue<string>()));
    }

    [Fact]
    public void Multi_valued_attributes_add_without_duplicates_and_remove_by_filter()
    {
        var user = User();
        ScimPatch.Apply(user, Patch("""
            [
            { "op": "add", "path": "members", "value": [{ "value": "b" }, { "value": "c" }] },
            { "op": "remove", "path": "members[value eq \"a\"]" },
            { "op": "remove", "path": "members[value eq \"nobody\"]" }
            ]
            """), ScimConstants.Schemas.Group);

        Assert.Equal(["b", "c"], user["members"]!.AsArray().Select(m => m!["value"]!.GetValue<string>()));
    }

    [Fact]
    public void A_filtered_path_with_a_sub_attribute_changes_the_matching_items_or_creates_one()
    {
        var user = User();
        ScimPatch.Apply(user, Patch("""
            [
            { "op": "replace", "path": "emails[type eq \"work\"].value", "value": "babs@example.com" },
            { "op": "add", "path": "phoneNumbers[type eq \"mobile\"].value", "value": "+1 555" }
            ]
            """), ScimConstants.Schemas.User);

        Assert.Equal("babs@example.com", user["emails"]![0]!["value"]!.GetValue<string>());
        var phone = user["phoneNumbers"]![0]!.AsObject();
        Assert.Equal("mobile", phone["type"]!.GetValue<string>());
        Assert.Equal("+1 555", phone["value"]!.GetValue<string>());
    }

    [Fact]
    public void Replace_of_a_whole_multi_valued_attribute_takes_the_new_list()
    {
        var user = User();
        ScimPatch.Apply(user, Patch("""[{ "op": "replace", "path": "members", "value": [{ "value": "z" }] }]"""), ScimConstants.Schemas.Group);
        Assert.Equal(["z"], user["members"]!.AsArray().Select(m => m!["value"]!.GetValue<string>()));
    }

    [Theory]
    [InlineData("""[]""", ScimTypes.InvalidSyntax)]
    [InlineData("""[{ "op": "move", "path": "a", "value": 1 }]""", ScimTypes.InvalidSyntax)]
    [InlineData("""[{ "op": "remove" }]""", ScimTypes.NoTarget)]
    [InlineData("""[{ "op": "add", "value": "not an object" }]""", ScimTypes.InvalidValue)]
    [InlineData("""[{ "op": "add", "path": "emails[type ne \"work\"].value", "value": "x" }]""", ScimTypes.NoTarget)]
    [InlineData("""[{ "op": "add", "path": "a.b.c", "value": "x" }]""", ScimTypes.InvalidPath)]
    public void Rejects_malformed_operations(string operations, string scimType)
    {
        var user = User();
        var error = Assert.Throws<ScimException>(() => ScimPatch.Apply(user, Patch(operations), ScimConstants.Schemas.User));
        Assert.Equal(400, error.Status);
        Assert.Equal(scimType, error.ScimType);
    }
}
