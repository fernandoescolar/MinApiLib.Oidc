// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Users;

public sealed class DeleteUserTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Users";

    [Fact]
    public async Task Returns_204_and_the_user_is_gone()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");

        var response = await DeleteAsync($"{Endpoint}/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync($"{Endpoint}/{id}")).StatusCode);
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        var response = await DeleteAsync(Endpoint + "/unknown");

        await AssertScimErrorAsync(response, HttpStatusCode.NotFound);
    }
}
