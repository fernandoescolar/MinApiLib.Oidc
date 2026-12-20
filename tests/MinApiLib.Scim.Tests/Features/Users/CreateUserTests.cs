// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Users;

public sealed class CreateUserTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Users";

    [Fact]
    public async Task Returns_201_with_the_location_of_the_user()
    {
        var response = await SendAsync(HttpMethod.Post, Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsync(response);
        var location = $"http://localhost{Endpoint}/{body.GetProperty("id").GetString()}";
        Assert.Equal(location, response.Headers.Location?.ToString());
        Assert.Equal(location, body.GetProperty("meta").GetProperty("location").GetString());
        await GetOkAsync(response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task Returns_400_when_the_body_is_not_valid_json()
    {
        var response = await SendAsync(HttpMethod.Post, Endpoint, "{");

        await AssertScimErrorAsync(response, HttpStatusCode.BadRequest, ScimTypes.InvalidSyntax);
    }

    [Fact]
    public async Task Returns_409_when_the_userName_is_taken()
    {
        await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");

        var response = await SendAsync(HttpMethod.Post, Endpoint, """{"userName":"BJENSEN"}""");

        await AssertScimErrorAsync(response, HttpStatusCode.Conflict, ScimTypes.Uniqueness);
    }

    [Fact]
    public async Task Returns_415_when_the_body_is_not_json()
    {
        var response = await SendAsync(HttpMethod.Post, Endpoint, "<x/>", "application/xml");

        await AssertScimErrorAsync(response, HttpStatusCode.UnsupportedMediaType);
    }
}
