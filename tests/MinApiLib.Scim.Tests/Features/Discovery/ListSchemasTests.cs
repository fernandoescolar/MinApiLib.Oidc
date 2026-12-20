// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Discovery;

public sealed class ListSchemasTests : ScimEndpointTest
{
    [Fact]
    public async Task Returns_200_with_the_user_extension_and_group_schemas()
    {
        var schemas = await GetOkAsync("/scim/v2/Schemas");

        Assert.Equal(3, schemas.GetProperty("totalResults").GetInt32());
        Assert.Equal(
            [ScimConstants.Schemas.User, ScimConstants.Schemas.EnterpriseUser, ScimConstants.Schemas.Group],
            schemas.GetProperty("Resources").EnumerateArray().Select(s => s.GetProperty("id").GetString()));
    }
}
