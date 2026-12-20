// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Clients;

internal static class ClientProtocolExtensions
{
    /// <summary>Whether the client uses the OAuth endpoints: OpenID Connect is a layer over OAuth, so both do.</summary>
    public static bool UsesOAuthEndpoints(this Client client)
        => client.ProtocolType is OidcServerConstants.ProtocolTypes.OpenIdConnect or OidcServerConstants.ProtocolTypes.OAuth;
}
