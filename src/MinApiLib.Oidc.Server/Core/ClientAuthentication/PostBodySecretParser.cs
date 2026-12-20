// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.ClientAuthentication;

/// <summary>
/// Parses a POST body for secrets
/// </summary>
[RegisterInIServiceCollection(typeof(ISecretParser))]
public class PostBodySecretParser : ISecretParser
{
    private readonly ILogger _logger;
    private readonly OidcServerOptions _options;

    /// <summary>
    /// Creates the parser with options
    /// </summary>
    /// <param name="options">OidcServer options</param>
    /// <param name="logger">Logger</param>
    public PostBodySecretParser(OidcServerOptions options, ILogger<PostBodySecretParser> logger)
    {
        _logger = logger;
        _options = options;
    }

    /// <summary>
    /// Returns the authentication method name that this parser implements
    /// </summary>
    /// <value>
    /// The authentication method.
    /// </value>
    public string AuthenticationMethod => OidcConstants.EndpointAuthenticationMethods.PostBody;

    /// <summary>
    /// Tries to find a secret on the context that can be used for authentication
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>
    /// A parsed secret
    /// </returns>
    public async Task<ParsedSecret?> ParseAsync(HttpContext context)
    {
        _logger.StartParsingSecretInPostBody();

        if (!context.Request.HasApplicationFormContentType())
        {
            _logger.ContentTypeNotForm();
            return null;
        }

        var body = await context.Request.ReadFormAsync(context.RequestAborted);

        if (body != null)
        {
            var id = body["client_id"].FirstOrDefault();
            var secret = body["client_secret"].FirstOrDefault();

            if (id.IsPresent())
            {
                if (id.Length > _options.InputLengthRestrictions.ClientId)
                {
                    _logger.ClientIdTooLong();
                    return null;
                }

                if (secret.IsPresent())
                {
                    if (secret.Length > _options.InputLengthRestrictions.ClientSecret)
                    {
                        _logger.ClientSecretTooLong();
                        return null;
                    }

                    return new ParsedSecret
                    {
                        Id = id,
                        Credential = secret,
                        Type = OidcServerConstants.ParsedSecretTypes.SharedSecret
                    };
                }
                else
                {
                    _logger.ClientIdWithoutSecretFound();

                    return new ParsedSecret
                    {
                        Id = id,
                        Type = OidcServerConstants.ParsedSecretTypes.NoSecret
                    };
                }
            }
        }

        _logger.NoSecretInPostBody();
        return null;
    }
}
