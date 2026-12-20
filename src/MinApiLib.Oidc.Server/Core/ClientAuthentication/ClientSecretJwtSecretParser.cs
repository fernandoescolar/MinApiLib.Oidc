// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.ClientAuthentication;

/// <summary>
/// Finds a client assertion signed with an HMAC in the request body: the <c>client_secret_jwt</c> client
/// authentication method of OpenID Connect Core section 9 (RFC 7523).
/// </summary>
public class ClientSecretJwtSecretParser : JwtBearerClientAssertionSecretParser
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ClientSecretJwtSecretParser"/> class.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <param name="logger">The logger.</param>
    public ClientSecretJwtSecretParser(OidcServerOptions options, ILogger<ClientSecretJwtSecretParser> logger)
        : base(options, logger)
    {
    }

    /// <inheritdoc />
    public override string AuthenticationMethod => OidcConstants.EndpointAuthenticationMethods.ClientSecretJwt;

    /// <inheritdoc />
    protected override bool HandlesAlgorithm(string? algorithm) => !base.HandlesAlgorithm(algorithm);
}
