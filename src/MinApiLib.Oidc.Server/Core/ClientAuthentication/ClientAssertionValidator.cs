// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.ClientAuthentication;

/// <summary>
/// The checks that <c>private_key_jwt</c> and <c>client_secret_jwt</c> assertions share (RFC 7523 section 3): the
/// signature, <c>iss</c> and <c>sub</c>, <c>aud</c>, <c>exp</c>, and a <c>jti</c> that is accepted once.
/// </summary>
internal static class ClientAssertionValidator
{
    public static async Task<bool> ValidateAsync(
        string assertion,
        string clientId,
        IReadOnlyCollection<SecurityKey> keys,
        IEnumerable<string> algorithms,
        string replayPurpose,
        IIssuerNameService issuerNameService,
        IReplayCache replayCache,
        ILogger logger)
    {
        // RFC 7523 section 3 and RFC 9700 section 4.15: the audience is the token endpoint URL or the issuer identifier.
        var issuer = await issuerNameService.GetCurrentAsync();
        var validAudiences = new[]
        {
            string.Concat(issuer.EnsureTrailingSlash(), Constants.ProtocolRoutePaths.Token),
            issuer
        };

        var tokenValidationParameters = new TokenValidationParameters
        {
            IssuerSigningKeys = keys,
            ValidateIssuerSigningKey = true,

            ValidIssuer = clientId,
            ValidateIssuer = true,

            ValidAudiences = validAudiences,
            ValidateAudience = true,

            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidAlgorithms = algorithms,

            ClockSkew = TimeSpan.FromMinutes(5)
        };
        try
        {
            var handler = new JwtSecurityTokenHandler();
            handler.ValidateToken(assertion, tokenValidationParameters, out var token);

            var jwtToken = (JwtSecurityToken)token;
            if (jwtToken.Subject != jwtToken.Issuer)
            {
                logger.InvalidSubOrIss();
                return false;
            }

            var exp = jwtToken.Payload.Expiration;
            if (!exp.HasValue)
            {
                logger.ExpMissing();
                return false;
            }

            var jti = jwtToken.Payload.Jti;
            if (jti.IsMissing())
            {
                logger.JtiMissing();
                return false;
            }

            if (!await replayCache.TryAddAsync(replayPurpose, jti, DateTimeOffset.FromUnixTimeSeconds(exp.Value).AddMinutes(5)))
            {
                logger.JtiReplayDetected();
                return false;
            }

            return true;
        }
        catch (Exception e)
        {
            logger.JwtTokenValidationError(e);
            return false;
        }
    }
}
