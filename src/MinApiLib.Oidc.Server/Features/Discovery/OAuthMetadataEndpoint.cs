// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Discovery;

/// <summary>
/// The authorization server metadata endpoint (RFC 8414).
/// </summary>
internal abstract record OAuthMetadataEndpoint(string Path) : GetHandlerAsync<OAuthMetadataEndpoint.Request>(Path)
{
    public readonly record struct Request(
        HttpContext HttpContext,
        [FromServices] OidcServerOptions Options,
        [FromServices] IDiscoveryResponseGenerator ResponseGenerator,
        [FromServices] IResourceStore Resources,
        [FromServices] ILogger<OAuthMetadataEndpoint> Logger);

    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder.AsOidcServerEndpoint(EndpointNames.Discovery, Path, GetType());

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var context = request.HttpContext;
        request.Logger.StartDiscoveryRequest();

        if (!request.Options.Endpoints.EnableDiscoveryEndpoint)
        {
            request.Logger.DiscoveryEndpointDisabled();
            return new StatusCodeResult(HttpStatusCode.NotFound);
        }

        var discovery = await request.ResponseGenerator.CreateDiscoveryDocumentAsync(
            context.GetOidcServerBaseUrl().EnsureTrailingSlash(), context.GetOidcServerIssuerUri());
        var resources = await request.Resources.GetAllEnabledResourcesAsync();
        var identityScopes = resources.IdentityResources.Select(r => r.Name).ToHashSet(StringComparer.Ordinal);

        return new DiscoveryDocumentResult(OAuthMetadata.From(discovery, identityScopes), request.Options.Discovery.ResponseCacheInterval);
    }
}

// The route. MinApiLib maps every non-abstract endpoint record of the assembly.
internal sealed record OAuthMetadataRoute() : OAuthMetadataEndpoint(OidcServerEndpoint.Route(ProtocolRoutePaths.OAuthMetadata));
