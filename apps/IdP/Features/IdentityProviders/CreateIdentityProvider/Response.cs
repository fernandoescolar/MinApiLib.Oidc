// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateIdentityProvider;

public sealed record Response(string Alias, string DisplayName, bool Enabled, string Authority, string ClientId, bool HasClientSecret, IReadOnlyList<string> Scopes,
    bool GetClaimsFromUserInfoEndpoint, bool UsePkce, bool AutoProvision, bool TrustEmail, bool ShowOnLoginPage, int Order,
    string CallbackPath, DateTime CreatedAt, DateTime UpdatedAt, long LinkedUsers)
{
    /// <summary>The provider, without its secret, and how many users have an account of it linked.</summary>
    public static async Task<Response> FromAsync(IdentityProviderDocument p, IdPMongoContext db, CancellationToken cancellationToken)
        => new(p.Alias, p.DisplayName, p.Enabled, p.Authority, p.ClientId, !string.IsNullOrEmpty(p.ClientSecret), p.Scopes, p.GetClaimsFromUserInfoEndpoint, p.UsePkce,
            p.AutoProvision, p.TrustEmail, p.ShowOnLoginPage, p.Order, p.CallbackPath, p.CreatedAt, p.UpdatedAt,
            await db.Users.CountDocumentsAsync(Builders<IdPUser>.Filter.ElemMatch(u => u.Logins, l => l.LoginProvider == p.Alias), cancellationToken: cancellationToken));
}
