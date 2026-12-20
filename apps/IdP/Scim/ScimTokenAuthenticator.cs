// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>
/// Authentication of the SCIM endpoints: a bearer token created in the administration console (stored hashed in
/// <see cref="IdPMongoContext.ScimTokens"/>), or an access token of this server for the <c>OidcServerApi</c> scope
/// issued to a user with the <c>admin</c> role.
/// </summary>
public sealed class ScimTokenAuthenticator(IdPMongoContext db) : IScimAuthenticator
{
    public const string Scheme = "ScimToken";

    /// <summary>The prefix of the generated tokens, so they are recognizable in configuration.</summary>
    public const string Prefix = "scim_";

    public static string Generate() => Prefix + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<ClaimsPrincipal?> AuthenticateAsync(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = header["Bearer ".Length..].Trim();
        if (token.Length == 0)
        {
            return null;
        }

        var hash = Hash(token);
        var document = await db.ScimTokens.Find(t => t.Hash == hash).FirstOrDefaultAsync(http.RequestAborted);
        if (document != null)
        {
            var now = DateTime.UtcNow;
            if (document.ExpiresAt != null && document.ExpiresAt <= now)
            {
                return null;
            }

            if (document.LastUsedAt == null || now - document.LastUsedAt > TimeSpan.FromMinutes(1))
            {
                await db.ScimTokens.UpdateOneAsync(t => t.Id == document.Id, Builders<ScimTokenDocument>.Update.Set(t => t.LastUsedAt, now), cancellationToken: http.RequestAborted);
            }

            var identity = new ClaimsIdentity([new Claim(JwtClaimTypes.Subject, "scim:" + document.Id), new Claim(JwtClaimTypes.Name, document.Name)], Scheme, JwtClaimTypes.Name, JwtClaimTypes.Role);
            return new ClaimsPrincipal(identity);
        }

        if (token.StartsWith(Prefix, StringComparison.Ordinal))
        {
            // A SCIM token that is unknown, revoked or expired; not an access token.
            return null;
        }

        var result = await http.AuthenticateAsync(OidcServerConstants.LocalApi.AuthenticationScheme);
        return result is { Succeeded: true, Principal: var principal } && principal.IsAdmin() ? principal : null;
    }
}
