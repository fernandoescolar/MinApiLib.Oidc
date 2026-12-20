// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features;

/// <summary>Every endpoint answers 401 as a SCIM error without a valid token.</summary>
public sealed class AuthenticationTests : ScimEndpointTest
{
    [Theory]
    [InlineData("GET", "/scim/v2/Users")]
    [InlineData("POST", "/scim/v2/Users/.search")]
    [InlineData("GET", "/scim/v2/Users/x")]
    [InlineData("POST", "/scim/v2/Users")]
    [InlineData("PUT", "/scim/v2/Users/x")]
    [InlineData("PATCH", "/scim/v2/Users/x")]
    [InlineData("DELETE", "/scim/v2/Users/x")]
    [InlineData("GET", "/scim/v2/Groups")]
    [InlineData("POST", "/scim/v2/Groups/.search")]
    [InlineData("GET", "/scim/v2/Groups/x")]
    [InlineData("POST", "/scim/v2/Groups")]
    [InlineData("PUT", "/scim/v2/Groups/x")]
    [InlineData("PATCH", "/scim/v2/Groups/x")]
    [InlineData("DELETE", "/scim/v2/Groups/x")]
    [InlineData("GET", "/scim/v2/ServiceProviderConfig")]
    [InlineData("GET", "/scim/v2/ResourceTypes")]
    [InlineData("GET", "/scim/v2/ResourceTypes/User")]
    [InlineData("GET", "/scim/v2/Schemas")]
    [InlineData("GET", "/scim/v2/Schemas/urn:ietf:params:scim:schemas:core:2.0:Group")]
    public async Task Returns_401_without_the_token(string method, string path)
    {
        using var anonymous = Host.GetTestClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative))
        {
            Content = method is "GET" or "DELETE" ? null : new StringContent("{}", Encoding.UTF8, ScimConstants.MediaType),
        };

        var response = await anonymous.SendAsync(request, TestContext.Current.CancellationToken);

        await AssertScimErrorAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal("Bearer realm=\"scim\"", response.Headers.WwwAuthenticate.ToString());
    }
}
