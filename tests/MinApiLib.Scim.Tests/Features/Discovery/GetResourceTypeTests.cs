// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Discovery;

public sealed class GetResourceTypeTests : ScimEndpointTest
{
    [Fact]
    public async Task Returns_200_with_the_resource_type()
    {
        var type = await GetOkAsync("/scim/v2/ResourceTypes/user");

        Assert.Equal("User", type.GetProperty("id").GetString());
        Assert.Equal("/Users", type.GetProperty("endpoint").GetString());
    }

    [Fact]
    public async Task Returns_404_when_the_resource_type_does_not_exist()
    {
        var response = await GetAsync("/scim/v2/ResourceTypes/Device");

        await AssertScimErrorAsync(response, HttpStatusCode.NotFound);
    }
}
