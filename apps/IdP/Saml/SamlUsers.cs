// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>What an application of SAML knows of a user.</summary>
public sealed class SamlUsers(IProfileService profile)
{
    /// <summary>The identifier of the user for the application, or null when the user does not have what it is made of.</summary>
    public static SamlNameId? NameIdOf(SamlApplicationDocument application, IdPUser user, string sessionId) => application.UserId switch
    {
        SamlUserId.Email => user is { EmailConfirmed: true, Email.Length: > 0 } ? new(user.Email, SamlConstants.NameIdFormats.EmailAddress) : null,
        SamlUserId.UserName => IsTheirs(user) ? new(user.UserName!, SamlConstants.NameIdFormats.Unspecified) : null,
        SamlUserId.Transient => new("_" + Hash("user", application.EntityId, sessionId), SamlConstants.NameIdFormats.Transient),
        _ => new(Hash("user", application.EntityId, user.Id), SamlConstants.NameIdFormats.Persistent)
    };

    /// <summary>The session of the user in the application. It does not say which one is here.</summary>
    public static string SessionIndexOf(SamlApplicationDocument application, string sessionId) => "_" + Hash("session", application.EntityId, sessionId);

    /// <summary>The attributes that the application is registered with, for those the user has.</summary>
    public async Task<IReadOnlyList<SamlClaim>> GetAttributesAsync(SamlApplicationDocument application, Client client, ClaimsPrincipal principal, IdPUser user)
    {
        if (application.Attributes.Count == 0)
        {
            return [];
        }

        var context = new ProfileDataRequestContext(principal, client, "SamlAssertion", application.Attributes.Select(a => a.Claim).Distinct());
        await profile.GetProfileDataAsync(context);

        var claims = context.IssuedClaims.Append(new Claim(JwtClaimTypes.Subject, user.Id))
            .Where(claim => user.EmailConfirmed || claim.Type != JwtClaimTypes.Email)
            .ToLookup(claim => claim.Type, claim => claim.Value, StringComparer.Ordinal);

        return [.. application.Attributes
            .Where(attribute => claims.Contains(attribute.Claim))
            .Select(attribute => new SamlClaim(attribute.Name, [.. claims[attribute.Claim].Distinct()], attribute.NameFormat))];
    }

    // Anybody can register with the address of somebody else as the user name, and an application may take it for an address.
    private static bool IsTheirs(IdPUser user)
        => user.UserName is { Length: > 0 } name
            && (!name.Contains('@', StringComparison.Ordinal) || (user.EmailConfirmed && string.Equals(name, user.Email, StringComparison.OrdinalIgnoreCase)));

    private static string Hash(params string[] values) => Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', values))));
}
