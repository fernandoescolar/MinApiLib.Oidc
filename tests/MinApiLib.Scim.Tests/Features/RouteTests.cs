// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features;

/// <summary>The routes MapScim adds, with the names and tags the resource endpoints build from their resource type.</summary>
public class RouteTests : ScimEndpointTest
{
    [Fact]
    public void Maps_every_endpoint_with_its_route_name_and_tag()
    {
        var routes = Host.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(endpoint => (
                Name: endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName,
                Method: endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Single(),
                Route: endpoint.RoutePattern.RawText,
                Tag: endpoint.Metadata.GetMetadata<ITagsMetadata>()?.Tags.Single()))
            .OrderBy(route => route.Name, StringComparer.Ordinal)
            .Select(route => $"{route.Name} {route.Method} {route.Route} [{route.Tag}]")
            .ToList();

        string[] expected =
        [
            "ScimCreateGroup POST /scim/v2/Groups [SCIM Groups]",
            "ScimCreateUser POST /scim/v2/Users [SCIM Users]",
            "ScimDeleteGroup DELETE /scim/v2/Groups/{id} [SCIM Groups]",
            "ScimDeleteUser DELETE /scim/v2/Users/{id} [SCIM Users]",
            "ScimGetGroup GET /scim/v2/Groups/{id} [SCIM Groups]",
            "ScimGetResourceType GET /scim/v2/ResourceTypes/{id} [SCIM Discovery]",
            "ScimGetSchema GET /scim/v2/Schemas/{id} [SCIM Discovery]",
            "ScimGetServiceProviderConfig GET /scim/v2/ServiceProviderConfig [SCIM Discovery]",
            "ScimGetUser GET /scim/v2/Users/{id} [SCIM Users]",
            "ScimListGroups GET /scim/v2/Groups [SCIM Groups]",
            "ScimListResourceTypes GET /scim/v2/ResourceTypes [SCIM Discovery]",
            "ScimListSchemas GET /scim/v2/Schemas [SCIM Discovery]",
            "ScimListUsers GET /scim/v2/Users [SCIM Users]",
            "ScimPatchGroup PATCH /scim/v2/Groups/{id} [SCIM Groups]",
            "ScimPatchUser PATCH /scim/v2/Users/{id} [SCIM Users]",
            "ScimReplaceGroup PUT /scim/v2/Groups/{id} [SCIM Groups]",
            "ScimReplaceUser PUT /scim/v2/Users/{id} [SCIM Users]",
            "ScimSearchGroups POST /scim/v2/Groups/.search [SCIM Groups]",
            "ScimSearchUsers POST /scim/v2/Users/.search [SCIM Users]",
        ];
        Assert.Equal(expected, routes);
    }
}
