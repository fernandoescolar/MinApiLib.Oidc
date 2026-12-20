// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// The server repeats the claims of the first access token in the refreshed ones, unless the client asks for new ones.
/// Roles and groups are permissions, so here a token that carries them is always made again: who loses a role does not
/// keep it in the applications for as long as they refresh.
/// </summary>
public sealed class CurrentRolesOnRefresh : ICustomTokenRequestValidator
{
    public Task ValidateAsync(CustomTokenRequestValidationContext context)
    {
        var request = context.Result.ValidatedRequest;
        if (request?.RefreshToken?.AccessToken.Claims.Any(c => c.Type is JwtClaimTypes.Role or IdPClaimTypes.Groups) == true)
        {
            request.Client.UpdateAccessTokenClaimsOnRefresh = true;
        }

        return Task.CompletedTask;
    }
}
