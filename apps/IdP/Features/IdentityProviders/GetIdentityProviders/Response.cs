// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetIdentityProviders;

public sealed record ResponseItem(string Alias, string DisplayName, bool Enabled, string Authority, string ClientId, bool HasClientSecret, IReadOnlyList<string> Scopes,
    bool GetClaimsFromUserInfoEndpoint, bool UsePkce, bool AutoProvision, bool TrustEmail, bool ShowOnLoginPage, int Order,
    string CallbackPath, DateTime CreatedAt, DateTime UpdatedAt, long LinkedUsers);
