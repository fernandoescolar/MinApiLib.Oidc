// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Discovery;

/// <summary>
/// The metadata of the server for clients of plain OAuth (RFC 8414): the discovery document without what is only of OpenID Connect.
/// </summary>
internal static class OAuthMetadata
{
    private static readonly HashSet<string> OnlyOpenIdConnect = new(StringComparer.Ordinal)
    {
        OidcConstants.Discovery.UserInfoEndpoint,
        OidcConstants.Discovery.EndSessionEndpoint,
        OidcConstants.Discovery.CheckSessionIframe,
        OidcConstants.Discovery.FrontChannelLogoutSupported,
        OidcConstants.Discovery.FrontChannelLogoutSessionSupported,
        OidcConstants.Discovery.BackChannelLogoutSupported,
        OidcConstants.Discovery.BackChannelLogoutSessionSupported,
        OidcConstants.Discovery.ClaimsSupported,
        OidcConstants.Discovery.IdTokenSigningAlgorithmsSupported,
        OidcConstants.Discovery.SubjectTypesSupported
    };

    public static Dictionary<string, object> From(Dictionary<string, object> discovery, IReadOnlySet<string> identityScopes)
    {
        var metadata = discovery.Where(entry => !OnlyOpenIdConnect.Contains(entry.Key)).ToDictionary();

        Filter(metadata, OidcConstants.Discovery.ScopesSupported, scope => !identityScopes.Contains(scope));
        Filter(metadata, OidcConstants.Discovery.ResponseTypesSupported, type => !type.Contains(OidcConstants.ResponseTypes.IdToken, StringComparison.Ordinal));

        return metadata;
    }

    private static void Filter(Dictionary<string, object> metadata, string key, Func<string, bool> keep)
    {
        if (metadata.TryGetValue(key, out var value) && value is IEnumerable<string> values)
        {
            metadata[key] = values.Where(keep).ToArray();
        }
    }
}
