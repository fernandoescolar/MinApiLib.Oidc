// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Users;

public sealed class GetUserTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Users";

    [Fact]
    public async Task Returns_200_with_the_user_without_the_excluded_attributes()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");

        var body = await GetOkAsync($"{Endpoint}/{id}?excludedAttributes=active");

        Assert.Equal(id, body.GetProperty("id").GetString());
        Assert.True(body.TryGetProperty("userName", out _));
        Assert.False(body.TryGetProperty("active", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_attributes_are_invalid()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen"}""");

        var response = await GetAsync($"{Endpoint}/{id}?attributes=name[");

        await AssertScimErrorAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        var response = await GetAsync(Endpoint + "/unknown");

        await AssertScimErrorAsync(response, HttpStatusCode.NotFound);
    }
}
