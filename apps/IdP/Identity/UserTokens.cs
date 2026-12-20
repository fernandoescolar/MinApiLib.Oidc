// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// The tokens the applications hold for a user. The security stamp ends the sessions of this server when a credential
/// changes; this ends what the applications got in them. The consents stay.
/// </summary>
public sealed class UserTokens(IPersistedGrantStore grants)
{
    private static readonly string[] Types =
    [
        OidcServerConstants.PersistedGrantTypes.RefreshToken,
        OidcServerConstants.PersistedGrantTypes.ReferenceToken,
        OidcServerConstants.PersistedGrantTypes.AuthorizationCode,
        OidcServerConstants.PersistedGrantTypes.DeviceCode
    ];

    public async Task RevokeAsync(IdPUser user)
    {
        foreach (var type in Types)
        {
            await grants.RemoveAllAsync(new PersistedGrantFilter { SubjectId = user.Id, Type = type });
        }
    }
}
