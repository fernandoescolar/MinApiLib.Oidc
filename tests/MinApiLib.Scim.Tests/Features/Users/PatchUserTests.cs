// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Users;

public sealed class PatchUserTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Users";

    [Fact]
    public async Task Returns_200_with_the_operations_applied()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");

        var response = await SendAsync(HttpMethod.Patch, $"{Endpoint}/{id}", """{"Operations":[{"op":"Replace","path":"active","value":false},{"op":"add","path":"nickName","value":"Babs"}]}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.False(body.GetProperty("active").GetBoolean());
        Assert.Equal("Babs", body.GetProperty("nickName").GetString());
    }

    [Fact]
    public async Task Returns_400_when_an_operation_is_unknown()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");

        var response = await SendAsync(HttpMethod.Patch, $"{Endpoint}/{id}", """{"Operations":[{"op":"move","path":"userName","value":"x"}]}""");

        await AssertScimErrorAsync(response, HttpStatusCode.BadRequest, ScimTypes.InvalidSyntax);
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        var response = await SendAsync(HttpMethod.Patch, Endpoint + "/unknown", """{"Operations":[{"op":"Replace","path":"active","value":false},{"op":"add","path":"nickName","value":"Babs"}]}""");

        await AssertScimErrorAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Returns_409_when_the_userName_is_taken()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");
        await CreateAsync(Endpoint, """{"userName":"alice","active":true}""");

        var response = await SendAsync(HttpMethod.Patch, $"{Endpoint}/{id}", """{"Operations":[{"op":"replace","path":"userName","value":"alice"}]}""");

        await AssertScimErrorAsync(response, HttpStatusCode.Conflict, ScimTypes.Uniqueness);
    }

    [Fact]
    public async Task Returns_415_when_the_body_is_not_json()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:User"],"userName":"bjensen","active":true,"title":"Guide"}""");

        var response = await SendAsync(HttpMethod.Patch, $"{Endpoint}/{id}", "<x/>", "application/xml");

        await AssertScimErrorAsync(response, HttpStatusCode.UnsupportedMediaType);
    }
}
