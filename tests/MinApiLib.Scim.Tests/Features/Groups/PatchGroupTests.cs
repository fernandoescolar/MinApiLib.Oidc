// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Groups;

public sealed class PatchGroupTests : ScimEndpointTest
{
    private const string Endpoint = "/scim/v2/Groups";

    [Fact]
    public async Task Returns_200_with_the_operations_applied()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");

        var response = await SendAsync(HttpMethod.Patch, $"{Endpoint}/{id}", """{"Operations":[{"op":"add","path":"members","value":[{"value":"b"}]},{"op":"remove","path":"members[value eq \"a\"]"}]}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.Equal(["b"], body.GetProperty("members").EnumerateArray().Select(m => m.GetProperty("value").GetString()));
    }

    [Fact]
    public async Task Returns_400_when_an_operation_is_unknown()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");

        var response = await SendAsync(HttpMethod.Patch, $"{Endpoint}/{id}", """{"Operations":[{"op":"move","path":"displayName","value":"x"}]}""");

        await AssertScimErrorAsync(response, HttpStatusCode.BadRequest, ScimTypes.InvalidSyntax);
    }

    [Fact]
    public async Task Returns_404_when_the_group_does_not_exist()
    {
        var response = await SendAsync(HttpMethod.Patch, Endpoint + "/unknown", """{"Operations":[{"op":"add","path":"members","value":[{"value":"b"}]},{"op":"remove","path":"members[value eq \"a\"]"}]}""");

        await AssertScimErrorAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Returns_409_when_the_displayName_is_taken()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");
        await CreateAsync(Endpoint, """{"displayName":"Admins"}""");

        var response = await SendAsync(HttpMethod.Patch, $"{Endpoint}/{id}", """{"Operations":[{"op":"replace","path":"displayName","value":"Admins"}]}""");

        await AssertScimErrorAsync(response, HttpStatusCode.Conflict, ScimTypes.Uniqueness);
    }

    [Fact]
    public async Task Returns_415_when_the_body_is_not_json()
    {
        var id = await CreateAsync(Endpoint, """{"schemas":["urn:ietf:params:scim:schemas:core:2.0:Group"],"displayName":"Staff","members":[{"value":"a"}]}""");

        var response = await SendAsync(HttpMethod.Patch, $"{Endpoint}/{id}", "<x/>", "application/xml");

        await AssertScimErrorAsync(response, HttpStatusCode.UnsupportedMediaType);
    }
}
