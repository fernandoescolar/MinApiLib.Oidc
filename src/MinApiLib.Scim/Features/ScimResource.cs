// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features;

/// <summary>A resource type the resource endpoints serve: its name, its endpoint and its core schema.</summary>
/// <param name="Name">The resource type: <c>User</c>.</param>
/// <param name="Endpoint">The endpoint, under the SCIM base path: <c>/Users</c>.</param>
/// <param name="Schema">The core schema of the resource.</param>
internal sealed record ScimResource(string Name, string Endpoint, string Schema)
{
    public static ScimResource User { get; } = new(ScimConstants.UserResourceType, ScimConstants.UsersEndpoint, ScimConstants.Schemas.User);

    public static ScimResource Group { get; } = new(ScimConstants.GroupResourceType, ScimConstants.GroupsEndpoint, ScimConstants.Schemas.Group);

    /// <summary>The plural, for the route names: <c>Users</c>.</summary>
    public string Plural => Endpoint.TrimStart('/');

    /// <summary>The OpenAPI tag: <c>SCIM Users</c>.</summary>
    public string Tag => "SCIM " + Plural;

    /// <summary>The route of the collection.</summary>
    public string Path => ScimConstants.Path + Endpoint;

    /// <summary>The route of one resource.</summary>
    public string ItemPath => Path + "/{id}";

    /// <summary>The route of a search in the body.</summary>
    public string SearchPath => Path + "/.search";
}
