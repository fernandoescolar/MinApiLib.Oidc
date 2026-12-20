// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests;

public class ScimFilterTests
{
    [Theory]
    [InlineData("userName eq \"bjensen\"", "userName eq \"bjensen\"")]
    [InlineData("name.familyName co \"O'Malley\"", "name.familyName co \"O'Malley\"")]
    [InlineData("userName sw \"J\"", "userName sw \"J\"")]
    [InlineData("urn:ietf:params:scim:schemas:core:2.0:User:userName sw \"J\"", "urn:ietf:params:scim:schemas:core:2.0:User:userName sw \"J\"")]
    [InlineData("title pr", "title pr")]
    [InlineData("meta.lastModified gt \"2011-05-13T04:42:34Z\"", "meta.lastModified gt \"2011-05-13T04:42:34Z\"")]
    [InlineData("title pr and userType eq \"Employee\"", "(title pr and userType eq \"Employee\")")]
    [InlineData("title pr or userType eq \"Intern\"", "(title pr or userType eq \"Intern\")")]
    [InlineData("userType eq \"Employee\" and (emails co \"example.com\" or emails.value co \"example.org\")", "(userType eq \"Employee\" and (emails co \"example.com\" or emails.value co \"example.org\"))")]
    [InlineData("userType ne \"Employee\" and not (emails co \"example.com\" or emails.value co \"example.org\")", "(userType ne \"Employee\" and not ((emails co \"example.com\" or emails.value co \"example.org\")))")]
    [InlineData("userType eq \"Employee\" and (emails.type eq \"work\")", "(userType eq \"Employee\" and emails.type eq \"work\")")]
    [InlineData("userType eq \"Employee\" and emails[type eq \"work\" and value co \"@example.com\"]", "(userType eq \"Employee\" and emails[(type eq \"work\" and value co \"@example.com\")])")]
    [InlineData("emails[type eq \"work\" and value co \"@example.com\"] or ims[type eq \"xmpp\" and value co \"@foo.com\"]", "(emails[(type eq \"work\" and value co \"@example.com\")] or ims[(type eq \"xmpp\" and value co \"@foo.com\")])")]
    public void Parses_the_examples_of_rfc_7644(string filter, string expected)
    {
        Assert.Equal(expected, ScimFilter.Parse(filter).ToString());
    }

    [Fact]
    public void And_binds_tighter_than_or_and_not_tighter_than_and()
    {
        var filter = Assert.IsType<ScimLogical>(ScimFilter.Parse("a eq 1 or b eq 2 and not (c eq 3)"));
        Assert.False(filter.And);
        var right = Assert.IsType<ScimLogical>(filter.Right);
        Assert.True(right.And);
        Assert.IsType<ScimNot>(right.Right);
    }

    [Fact]
    public void Values_keep_their_json_type()
    {
        var text = Assert.IsType<ScimComparison>(ScimFilter.Parse("userName EQ \"Bob \\\"the\\\" Builder\""));
        Assert.Equal("Bob \"the\" Builder", text.Value!.GetValue<string>());
        Assert.Equal("EQ", text.Operator);

        var boolean = Assert.IsType<ScimComparison>(ScimFilter.Parse("active eq true"));
        Assert.True(boolean.Value!.GetValue<bool>());

        var number = Assert.IsType<ScimComparison>(ScimFilter.Parse("age ge 21"));
        Assert.Equal(21m, number.Value!.GetValue<decimal>());

        var present = Assert.IsType<ScimComparison>(ScimFilter.Parse("title pr"));
        Assert.Null(present.Value);
    }

    [Fact]
    public void A_value_path_with_a_sub_attribute_becomes_a_value_filter()
    {
        // Not in the grammar of RFC 7644, but sent by provisioning systems.
        var filter = Assert.IsType<ScimValuePath>(ScimFilter.Parse("emails[type eq \"work\"].value eq \"a@b.c\""));
        Assert.Equal("emails", filter.Path.Attribute);
        Assert.Equal("(type eq \"work\" and value eq \"a@b.c\")", filter.Filter.ToString());
    }

    [Theory]
    [InlineData("userName xx \"a\"")]
    [InlineData("userName eq")]
    [InlineData("userName eq \"unterminated")]
    [InlineData("(userName eq \"a\"")]
    [InlineData("userName eq a")]
    [InlineData("userName eq \"a\" garbage")]
    [InlineData("emails[type eq \"work\"")]
    [InlineData("")]
    public void Rejects_what_is_not_a_filter(string filter)
    {
        var error = Assert.Throws<ScimException>(() => ScimFilter.Parse(filter));
        Assert.Equal(400, error.Status);
        Assert.Equal(ScimTypes.InvalidFilter, error.ScimType);
    }

    [Theory]
    [InlineData("userName", null, "userName", null, false)]
    [InlineData("name.givenName", null, "name", "givenName", false)]
    [InlineData("urn:ietf:params:scim:schemas:extension:enterprise:2.0:User:department", "urn:ietf:params:scim:schemas:extension:enterprise:2.0:User", "department", null, false)]
    [InlineData("urn:ietf:params:scim:schemas:extension:enterprise:2.0:User:manager.value", "urn:ietf:params:scim:schemas:extension:enterprise:2.0:User", "manager", "value", false)]
    [InlineData("members[value eq \"2819c223\"]", null, "members", null, true)]
    [InlineData("emails[type eq \"work\"].value", null, "emails", "value", true)]
    public void Parses_paths(string path, string? schema, string attribute, string? sub, bool filtered)
    {
        var parsed = ScimPath.Parse(path);
        Assert.Equal(schema, parsed.Schema);
        Assert.Equal(attribute, parsed.Attribute);
        Assert.Equal(sub, parsed.SubAttribute);
        Assert.Equal(filtered, parsed.ValueFilter != null);
        Assert.Equal(path, parsed.ToString());
    }

    [Fact]
    public void Evaluates_filters_against_items()
    {
        var item = JsonNode.Parse("""{"type":"work","value":"Bob@Example.com","primary":true,"weight":3}""")!;
        Assert.True(ScimFilterEvaluator.Matches(ScimFilter.Parse("type eq \"WORK\""), item));
        Assert.True(ScimFilterEvaluator.Matches(ScimFilter.Parse("value co \"example\" and primary eq true"), item));
        Assert.True(ScimFilterEvaluator.Matches(ScimFilter.Parse("primary eq \"True\""), item));
        Assert.True(ScimFilterEvaluator.Matches(ScimFilter.Parse("weight gt 2 and weight le 3"), item));
        Assert.True(ScimFilterEvaluator.Matches(ScimFilter.Parse("value pr and missing pr"), item) == false);
        Assert.True(ScimFilterEvaluator.Matches(ScimFilter.Parse("not (type eq \"home\")"), item));
        Assert.False(ScimFilterEvaluator.Matches(ScimFilter.Parse("value sw \"x\""), item));

        // Plain values compare as their own "value".
        Assert.True(ScimFilterEvaluator.Matches(ScimFilter.Parse("value eq \"admin\""), JsonValue.Create("Admin")));
    }
}
