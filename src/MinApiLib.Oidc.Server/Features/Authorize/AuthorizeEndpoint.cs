// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Authorize;

/// <summary>
/// The authorize endpoint. OpenID Connect requires both GET, with the parameters in the query, and POST, with them in
/// a form. Each method and path is one route record, at the end of this file.
/// </summary>
internal abstract record AuthorizeEndpoint(string Method, string Path) : EndpointHandlerAsync<AuthorizeEndpoint.Request>(Method, Path)
{
    public readonly record struct Request(
        HttpContext HttpContext,
        [FromServices] AuthorizeRequestProcessor Processor,
        [FromServices] IUserSession UserSession,
        [FromServices] ILogger<AuthorizeEndpoint> Logger);

    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder.AsOidcServerEndpoint(EndpointNames.Authorize, Path, GetType());

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        request.Logger.StartAuthorizeRequest();

        var values = await request.HttpContext.Request.ReadQueryOrFormParametersAsync(cancellationToken);
        if (values == null)
        {
            return new StatusCodeResult(HttpStatusCode.UnsupportedMediaType);
        }

        var user = await request.UserSession.GetUserAsync();
        var result = await request.Processor.ProcessAuthorizeRequestAsync(values, user, null);

        request.Logger.EndAuthorizeRequest(result.GetType().ToString());

        return result;
    }
}

// The routes. MinApiLib maps every non-abstract endpoint record of the assembly: the endpoint's path and, for
// the connect/ endpoints, its connect/mtls/ alias, which answers 404 unless mutual TLS uses the path mode.
internal sealed record AuthorizeGetRoute() : AuthorizeEndpoint(HttpMethods.Get, OidcServerEndpoint.Route(ProtocolRoutePaths.Authorize));
internal sealed record AuthorizeGetMutualTlsRoute() : AuthorizeEndpoint(HttpMethods.Get, OidcServerEndpoint.MutualTlsRoute(ProtocolRoutePaths.Authorize));
internal sealed record AuthorizePostRoute() : AuthorizeEndpoint(HttpMethods.Post, OidcServerEndpoint.Route(ProtocolRoutePaths.Authorize));
internal sealed record AuthorizePostMutualTlsRoute() : AuthorizeEndpoint(HttpMethods.Post, OidcServerEndpoint.MutualTlsRoute(ProtocolRoutePaths.Authorize));
