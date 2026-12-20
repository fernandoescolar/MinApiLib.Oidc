// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.ClientAuthentication;

/// <summary>
/// Parses a POST body for a JWT bearer client assertion
/// </summary>
public class JwtBearerClientAssertionSecretParser : ISecretParser
{
    private readonly OidcServerOptions _options;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="JwtBearerClientAssertionSecretParser"/> class.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <param name="logger">The logger.</param>
    public JwtBearerClientAssertionSecretParser(OidcServerOptions options, ILogger<JwtBearerClientAssertionSecretParser> logger)
        : this(options, (ILogger)logger)
    {
    }

    /// <summary>
    /// Initializes a new instance of a class derived from <see cref="JwtBearerClientAssertionSecretParser"/>.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <param name="logger">The logger.</param>
    protected JwtBearerClientAssertionSecretParser(OidcServerOptions options, ILogger logger)
    {
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// Returns the authentication method name that this parser implements
    /// </summary>
    /// <value>
    /// The authentication method.
    /// </value>
    public virtual string AuthenticationMethod => OidcConstants.EndpointAuthenticationMethods.PrivateKeyJwt;

    /// <summary>
    /// Tries to find a JWT client assertion token in the request body that can be used for authentication
    /// Used for "private_key_jwt" client authentication method as defined in http://openid.net/specs/openid-connect-core-1_0.html#ClientAuthentication
    /// </summary>
    /// <param name="context">The HTTP context</param>
    /// <returns>
    /// A parsed secret
    /// </returns>
    public async Task<ParsedSecret?> ParseAsync(HttpContext context)
    {
        _logger.StartParsingJwtClientAssertion();

        if (!context.Request.HasApplicationFormContentType())
        {
            _logger.ContentTypeNotForm();
            return null;
        }

        var body = await context.Request.ReadFormAsync(context.RequestAborted);

        if (body != null)
        {
            var clientAssertionType = body[OidcConstants.TokenRequest.ClientAssertionType].FirstOrDefault();
            var clientAssertion = body[OidcConstants.TokenRequest.ClientAssertion].FirstOrDefault();

            if (clientAssertion.IsPresent()
                && clientAssertionType == OidcConstants.ClientAssertionTypes.JwtBearer)
            {
                if (clientAssertion.Length > _options.InputLengthRestrictions.Jwt)
                {
                    _logger.ClientAssertionTooLong();
                    return null;
                }

                var clientId = GetClientIdFromToken(clientAssertion);
                if (!clientId.IsPresent())
                {
                    return null;
                }

                if (clientId.Length > _options.InputLengthRestrictions.ClientId)
                {
                    _logger.ClientIdTooLong();
                    return null;
                }

                var parsedSecret = new ParsedSecret
                {
                    Id = clientId,
                    Credential = clientAssertion,
                    Type = OidcServerConstants.ParsedSecretTypes.JwtBearer
                };

                return parsedSecret;
            }
        }

        _logger.NoJwtClientAssertionFound();
        return null;
    }

    /// <summary>
    /// Whether this parser handles assertions signed with the algorithm. HMAC assertions are <c>client_secret_jwt</c>,
    /// which <see cref="ClientSecretJwtSecretParser"/> handles, so one request never counts as two authentication methods.
    /// </summary>
    /// <param name="algorithm">The <c>alg</c> header of the assertion.</param>
    protected virtual bool HandlesAlgorithm(string? algorithm)
        => !OidcServerConstants.SupportedSymmetricSigningAlgorithms.Contains(algorithm, StringComparer.Ordinal);

    private string? GetClientIdFromToken(string token)
    {
        try
        {
            var jwt = new JwtSecurityToken(token);
            return HandlesAlgorithm(jwt.Header.Alg) ? jwt.Subject : null;
        }
        catch (Exception e)
        {
            _logger.CouldNotParseClientAssertion(e);
            return null;
        }
    }
}
