// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Users;

public sealed class ListUsersTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Users";

    [Fact]
    public async Task Returns_200_with_the_matching_page_and_the_selected_attributes()
    {
        await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");
        await CreateAsync(Endpoint, """{"userName":"alice","active":true}""");

        var list = await GetOkAsync(Endpoint + "?filter=userName%20eq%20%22bjensen%22&attributes=userName&startIndex=1&count=5");

        Assert.Equal(1, list.GetProperty("totalResults").GetInt32());
        Assert.Equal(1, list.GetProperty("itemsPerPage").GetInt32());
        Assert.Equal(1, list.GetProperty("startIndex").GetInt32());
        var listed = list.GetProperty("Resources")[0];
        Assert.Equal(["id", "schemas", "userName"], listed.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Returns_400_when_the_filter_is_invalid()
    {
        var response = await GetAsync(Endpoint + "?filter=userName%20zz%20%22x%22");

        await AssertScimErrorAsync(response, HttpStatusCode.BadRequest, ScimTypes.InvalidFilter);
    }
}
