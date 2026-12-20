// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Discovery;

public sealed class ListResourceTypesTests : ScimEndpointTest
{
    [Fact]
    public async Task Returns_200_with_the_user_and_group_resource_types()
    {
        var types = await GetOkAsync("/scim/v2/ResourceTypes");

        Assert.Equal(2, types.GetProperty("totalResults").GetInt32());
        Assert.Equal(["User", "Group"], types.GetProperty("Resources").EnumerateArray().Select(t => t.GetProperty("id").GetString()));
    }
}
