// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Groups;

public sealed class SearchGroupsTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Groups";

    [Fact]
    public async Task Returns_200_with_the_resources_the_body_asks_for()
    {
        await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");
        await CreateAsync(Endpoint, """{"displayName":"Admins"}""");

        var response = await SendAsync(HttpMethod.Post, Endpoint + "/.search", """{"schemas":["urn:ietf:params:scim:api:messages:2.0:SearchRequest"],"filter":"displayName sw \"St\"","excludedAttributes":["members"]}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await ReadAsync(response);
        Assert.Equal(1, list.GetProperty("totalResults").GetInt32());
        Assert.False(list.GetProperty("Resources")[0].TryGetProperty("members", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_filter_is_invalid()
    {
        var response = await SendAsync(HttpMethod.Post, Endpoint + "/.search", """{"filter":"displayName zz \"x\""}""");

        await AssertScimErrorAsync(response, HttpStatusCode.BadRequest, ScimTypes.InvalidFilter);
    }

    [Fact]
    public async Task Returns_415_when_the_body_is_not_json()
    {
        var response = await SendAsync(HttpMethod.Post, Endpoint + "/.search", "<x/>", "application/xml");

        await AssertScimErrorAsync(response, HttpStatusCode.UnsupportedMediaType);
    }
}
