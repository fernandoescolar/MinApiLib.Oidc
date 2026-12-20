// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Http;

internal static class ScimRouteHandlerBuilderExtensions
{
    /// <summary>Authenticates the endpoint with the <see cref="ScimEndpointFilter"/>, which answers 401 as a SCIM error.</summary>
    public static RouteHandlerBuilder AsScimEndpoint(this RouteHandlerBuilder builder)
        => builder
            .AddEndpointFilter<ScimEndpointFilter>()
            .Produces(StatusCodes.Status401Unauthorized, contentType: ScimConstants.MediaType);
}
