// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Groups;

public sealed class GetGroupTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Groups";

    [Fact]
    public async Task Returns_200_with_the_group_without_the_excluded_attributes()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");

        var body = await GetOkAsync($"{Endpoint}/{id}?excludedAttributes=members");

        Assert.Equal(id, body.GetProperty("id").GetString());
        Assert.True(body.TryGetProperty("displayName", out _));
        Assert.False(body.TryGetProperty("members", out _));
    }

    [Fact]
    public async Task Returns_404_when_the_group_does_not_exist()
    {
        var response = await GetAsync(Endpoint + "/unknown");

        await AssertScimErrorAsync(response, HttpStatusCode.NotFound);
    }
}
