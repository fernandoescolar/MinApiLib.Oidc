// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Users;

public sealed class SearchUsersTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Users";

    [Fact]
    public async Task Returns_200_with_the_resources_the_body_asks_for()
    {
        await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");
        await CreateAsync(Endpoint, """{"userName":"alice","active":true}""");

        var response = await SendAsync(HttpMethod.Post, Endpoint + "/.search", """{"schemas":["urn:ietf:params:scim:api:messages:2.0:SearchRequest"],"filter":"userName sw \"bj\"","excludedAttributes":["active"]}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await ReadAsync(response);
        Assert.Equal(1, list.GetProperty("totalResults").GetInt32());
        Assert.False(list.GetProperty("Resources")[0].TryGetProperty("active", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_filter_is_invalid()
    {
        var response = await SendAsync(HttpMethod.Post, Endpoint + "/.search", """{"filter":"userName zz \"x\""}""");

        await AssertScimErrorAsync(response, HttpStatusCode.BadRequest, ScimTypes.InvalidFilter);
    }

    [Fact]
    public async Task Returns_415_when_the_body_is_not_json()
    {
        var response = await SendAsync(HttpMethod.Post, Endpoint + "/.search", "<x/>", "application/xml");

        await AssertScimErrorAsync(response, HttpStatusCode.UnsupportedMediaType);
    }
}
