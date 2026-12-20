// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Discovery;

public sealed class GetSchemaTests : ScimEndpointTest
{
    [Fact]
    public async Task Returns_200_with_the_schema()
    {
        var schema = await GetOkAsync("/scim/v2/Schemas/" + ScimConstants.Schemas.Group);

        Assert.Equal("Group", schema.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Returns_404_when_the_schema_does_not_exist()
    {
        var response = await GetAsync("/scim/v2/Schemas/urn:example:unknown");

        await AssertScimErrorAsync(response, HttpStatusCode.NotFound);
    }
}
