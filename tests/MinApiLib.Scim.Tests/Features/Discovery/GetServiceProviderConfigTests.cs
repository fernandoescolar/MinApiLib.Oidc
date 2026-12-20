// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features.Discovery;

public sealed class GetServiceProviderConfigTests : ScimEndpointTest
{
    [Fact]
    public async Task Returns_200_with_the_configuration_from_the_options()
    {
        var config = await GetOkAsync("/scim/v2/ServiceProviderConfig");

        Assert.Equal("https://example.com/scim", config.GetProperty("documentationUri").GetString());
        Assert.Equal(200, config.GetProperty("filter").GetProperty("maxResults").GetInt32());
        Assert.Equal("http://localhost/scim/v2/ServiceProviderConfig", config.GetProperty("meta").GetProperty("location").GetString());
    }
}
