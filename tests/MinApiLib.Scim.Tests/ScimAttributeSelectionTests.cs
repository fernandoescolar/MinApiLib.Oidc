// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests;

public class ScimAttributeSelectionTests
{
    [Fact]
    public void Attributes_keep_only_what_is_asked_plus_schemas_and_id()
    {
        var selection = new ScimAttributeSelection("userName,urn:ietf:params:scim:schemas:core:2.0:User:emails", null);
        var resource = JsonNode.Parse("""{"schemas":[],"id":"1","userName":"a","emails":[],"name":{},"active":true}""")!.AsObject();
        selection.Project(resource);
        Assert.Equal(["schemas", "id", "userName", "emails"], resource.Select(p => p.Key));
        Assert.True(selection.Includes("EMAILS"));
        Assert.False(selection.Includes("members"));
    }

    [Fact]
    public void Excluded_attributes_are_dropped_but_never_schemas_or_id()
    {
        var selection = new ScimAttributeSelection(null, "members, id");
        var resource = JsonNode.Parse("""{"schemas":[],"id":"1","displayName":"g","members":[]}""")!.AsObject();
        selection.Project(resource);
        Assert.Equal(["schemas", "id", "displayName"], resource.Select(p => p.Key));
        Assert.False(selection.Includes("members"));
        Assert.True(selection.Includes("displayName"));
        Assert.True(ScimAttributeSelection.All.Includes("anything"));
    }
}
