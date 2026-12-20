// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Groups;

public sealed class ReplaceGroupTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Groups";

    [Fact]
    public async Task Returns_200_with_the_group_replaced()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");

        var response = await SendAsync(HttpMethod.Put, $"{Endpoint}/{id}", """{"displayName":"Everyone"}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.Equal("Everyone", body.GetProperty("displayName").GetString());
        Assert.False(body.TryGetProperty("members", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_body_is_not_valid_json()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");

        var response = await SendAsync(HttpMethod.Put, $"{Endpoint}/{id}", "{");

        await AssertScimErrorAsync(response, HttpStatusCode.BadRequest, ScimTypes.InvalidSyntax);
    }

    [Fact]
    public async Task Returns_404_when_the_group_does_not_exist()
    {
        var response = await SendAsync(HttpMethod.Put, Endpoint + "/unknown", """{"displayName":"Everyone"}""");

        await AssertScimErrorAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Returns_409_when_the_displayName_is_taken()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");
        await CreateAsync(Endpoint, """{"displayName":"Admins"}""");

        var response = await SendAsync(HttpMethod.Put, $"{Endpoint}/{id}", """{"displayName":"Admins"}""");

        await AssertScimErrorAsync(response, HttpStatusCode.Conflict, ScimTypes.Uniqueness);
    }

    [Fact]
    public async Task Returns_415_when_the_body_is_not_json()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");

        var response = await SendAsync(HttpMethod.Put, $"{Endpoint}/{id}", "<x/>", "application/xml");

        await AssertScimErrorAsync(response, HttpStatusCode.UnsupportedMediaType);
    }
}
