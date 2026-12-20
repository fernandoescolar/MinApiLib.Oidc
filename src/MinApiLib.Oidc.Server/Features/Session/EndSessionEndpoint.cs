// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Session;

/// <summary>
/// The end session endpoint: RP-initiated logout. It accepts GET, with the parameters in the query, and POST, with
/// them in a form. Each method and path is one route record, at the end of this file.
/// </summary>
internal abstract record EndSessionEndpoint(string Method, string Path) : EndpointHandlerAsync<EndSessionEndpoint.Request>(Method, Path)
{
    public readonly record struct Request(
        HttpContext HttpContext,
        [FromServices] IEndSessionRequestValidator EndSessionRequestValidator,
        [FromServices] IUserSession UserSession,
        [FromServices] ILogger<EndSessionEndpoint> Logger);

    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder.AsOidcServerEndpoint(EndpointNames.EndSession, Path, GetType());

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var logger = request.Logger;
        var parameters = await request.HttpContext.Request.ReadQueryOrFormParametersAsync(cancellationToken);
        if (parameters == null)
        {
            return new StatusCodeResult(HttpStatusCode.UnsupportedMediaType);
        }

        var user = await request.UserSession.GetUserAsync();
        logger.ProcessingSignoutRequest(user?.GetSubjectId() ?? "anonymous");

        var result = await request.EndSessionRequestValidator.ValidateAsync(parameters, user);

        if (result.IsError)
        {
            logger.ErrorProcessingEndSessionRequest(result.Error);
        }
        else
        {
            logger.SuccessValidatingEndSessionRequest(result.ValidatedRequest?.Client?.ClientId);
        }

        return new EndSessionResult(result);
    }
}

// The routes. MinApiLib maps every non-abstract endpoint record of the assembly: the endpoint's path and, for
// the connect/ endpoints, its connect/mtls/ alias, which answers 404 unless mutual TLS uses the path mode.
internal sealed record EndSessionGetRoute() : EndSessionEndpoint(HttpMethods.Get, OidcServerEndpoint.Route(ProtocolRoutePaths.EndSession));
internal sealed record EndSessionGetMutualTlsRoute() : EndSessionEndpoint(HttpMethods.Get, OidcServerEndpoint.MutualTlsRoute(ProtocolRoutePaths.EndSession));
internal sealed record EndSessionPostRoute() : EndSessionEndpoint(HttpMethods.Post, OidcServerEndpoint.Route(ProtocolRoutePaths.EndSession));
internal sealed record EndSessionPostMutualTlsRoute() : EndSessionEndpoint(HttpMethods.Post, OidcServerEndpoint.MutualTlsRoute(ProtocolRoutePaths.EndSession));
