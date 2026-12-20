// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// The free attributes of a user become claims, and the applications trust them. So a user writes only the ones about
/// its profile, and no attribute takes the place of a claim that this server gives.
/// </summary>
public static class ProfileAttributes
{
    /// <summary>What a user can write about itself, when <c>IdP:Profile:EditableAttributes</c> does not say.</summary>
    private static readonly List<string> Editable =
    [
        JwtClaimTypes.NickName, JwtClaimTypes.MiddleName, JwtClaimTypes.Picture, JwtClaimTypes.Profile, JwtClaimTypes.WebSite,
        JwtClaimTypes.Gender, JwtClaimTypes.BirthDate, JwtClaimTypes.Locale, JwtClaimTypes.ZoneInfo
    ];

    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        JwtClaimTypes.Subject, JwtClaimTypes.Role, IdPClaimTypes.Groups, JwtClaimTypes.Name, JwtClaimTypes.GivenName, JwtClaimTypes.FamilyName,
        JwtClaimTypes.PreferredUserName, JwtClaimTypes.Email, JwtClaimTypes.EmailVerified, JwtClaimTypes.PhoneNumber, JwtClaimTypes.PhoneNumberVerified,
        JwtClaimTypes.UpdatedAt, JwtClaimTypes.AuthenticationMethod, JwtClaimTypes.AuthenticationTime, JwtClaimTypes.AuthenticationContextClassReference,
        JwtClaimTypes.IdentityProvider, JwtClaimTypes.SessionId, JwtClaimTypes.Issuer, JwtClaimTypes.Audience, JwtClaimTypes.AuthorizedParty,
        JwtClaimTypes.Expiration, JwtClaimTypes.IssuedAt, JwtClaimTypes.NotBefore, JwtClaimTypes.JwtId, JwtClaimTypes.Nonce, JwtClaimTypes.Scope,
        JwtClaimTypes.ClientId, JwtClaimTypes.Actor, JwtClaimTypes.MayAct, JwtClaimTypes.Confirmation, JwtClaimTypes.AccessTokenHash,
        JwtClaimTypes.AuthorizationCodeHash, JwtClaimTypes.StateHash, OidcIdentityConstants.SecurityStampClaimType
    };

    /// <summary>The attributes a user can write, without the ones that can never be one.</summary>
    public static IReadOnlyList<string> EditableBy(IdPOptions options)
        => (options.Profile.EditableAttributes ?? Editable).Where(name => !IsReserved(name)).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>Whether it is the name of a claim that this server gives, which an attribute cannot be.</summary>
    public static bool IsReserved(string name) => Reserved.Contains(name);
}
