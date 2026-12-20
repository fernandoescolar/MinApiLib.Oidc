// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Tokens;

/// <summary>
/// The token endpoint.
/// </summary>
internal abstract record TokenEndpoint(string Path) : PostHandlerAsync<TokenEndpoint.Request>(Path)
{
    public readonly record struct Request(
        HttpContext HttpContext,
        [FromServices] IClientSecretValidator ClientValidator,
        [FromServices] ITokenRequestValidator RequestValidator,
        [FromServices] ITokenResponseGenerator ResponseGenerator,
        [FromServices] IEventService Events,
        [FromServices] IDPoPProofValidator DPoPProofValidator,
        [FromServices] ILogger<TokenEndpoint> Logger);

    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder.AsOidcServerEndpoint(EndpointNames.Token, Path, GetType());

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var context = request.HttpContext;
        var logger = request.Logger;
        logger.ProcessingTokenRequest();

        if (!context.Request.HasApplicationFormContentType())
        {
            logger.InvalidHttpRequestForTokenEndpoint();
            return Error(OidcConstants.TokenErrors.InvalidRequest);
        }

        logger.StartTokenRequest();

        var clientResult = await request.ClientValidator.ValidateAsync(context);

        if (clientResult.Client == null)
        {
            return Error(OidcConstants.TokenErrors.InvalidClient);
        }

        // RFC 9449 section 5: a DPoP proof binds the issued tokens to the client's key.
        var dpopResult = await DPoPRequest.ValidateProofAsync(context, request.DPoPProofValidator);
        if (dpopResult is { IsError: true })
        {
            return Error(dpopResult.Error, dpopResult.ErrorDescription);
        }

        var form = await context.Request.ReadFormParametersAsync(cancellationToken);
        logger.CallingIntoTokenRequestValidator(request.RequestValidator.GetType().FullName);
        var requestResult = await request.RequestValidator.ValidateRequestAsync(form, clientResult, dpopResult);

        if (requestResult.IsError)
        {
            await request.Events.RaiseAsync(requestResult.ToTokenIssuedFailureEvent());
            return Error(requestResult.Error, requestResult.ErrorDescription, requestResult.CustomResponse);
        }

        logger.CallingIntoTokenRequestResponseGenerator(request.ResponseGenerator.GetType().FullName);
        var response = await request.ResponseGenerator.ProcessAsync(requestResult);

        await request.Events.RaiseAsync(response.ToTokenIssuedSuccessEvent(requestResult));
        LogTokens(logger, response, requestResult);

        logger.TokenRequestSuccess();
        return new TokenResult(response);
    }

    private static TokenErrorResult Error(string error, string? errorDescription = null, Dictionary<string, object>? custom = null)
    {
        var response = new TokenErrorResponse
        {
            Error = error,
            ErrorDescription = errorDescription,
            Custom = custom
        };

        return new TokenErrorResult(response);
    }

    private static void LogTokens(ILogger logger, TokenResponse response, TokenRequestValidationResult requestResult)
    {
        var clientId = $"{requestResult.ValidatedRequest.Client.ClientId} ({requestResult.ValidatedRequest.Client?.ClientName ?? "no name set"})";
        var subjectId = requestResult.ValidatedRequest.Subject?.GetSubjectId() ?? "no subject";

        if (response.IdentityToken != null)
        {
            logger.IdentityTokenIssued(clientId, subjectId, response.IdentityToken.Obfuscate());
        }
        if (response.RefreshToken != null)
        {
            logger.RefreshTokenIssued(clientId, subjectId, response.RefreshToken.Obfuscate());
        }
        if (response.AccessToken != null)
        {
            logger.AccessTokenIssued(clientId, subjectId, response.AccessToken.Obfuscate());
        }
    }
}

// The routes. MinApiLib maps every non-abstract endpoint record of the assembly: the endpoint's path and, for
// the connect/ endpoints, its connect/mtls/ alias, which answers 404 unless mutual TLS uses the path mode.
internal sealed record TokenRoute() : TokenEndpoint(OidcServerEndpoint.Route(ProtocolRoutePaths.Token));
internal sealed record TokenMutualTlsRoute() : TokenEndpoint(OidcServerEndpoint.MutualTlsRoute(ProtocolRoutePaths.Token));
