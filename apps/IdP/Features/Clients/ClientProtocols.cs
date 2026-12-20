// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The protocols a client can use. It is chosen when the client is created, and it does not change.</summary>
public static class ClientProtocols
{
    private static readonly string[] Known = [OidcServerConstants.ProtocolTypes.OpenIdConnect, OidcServerConstants.ProtocolTypes.OAuth, OidcServerConstants.ProtocolTypes.Saml2p];

    public static bool IsKnown(string? protocol) => Known.Contains(protocol, StringComparer.Ordinal);

    public static bool IsSaml(Client client) => client.ProtocolType == OidcServerConstants.ProtocolTypes.Saml2p;

    /// <summary>The client as JSON, with its secrets by fingerprint and, for SAML, its settings.</summary>
    public static async Task<JsonObject> ToJsonAsync(Client client, IIdPDatabase db, CancellationToken cancellationToken)
    {
        var node = AdminJson.With(client, client.ClientSecrets);
        if (IsSaml(client))
        {
            node["saml"] = SamlSettings.ToJson(await db.SamlApplications.FindAsync(a => a.ClientId == client.ClientId, cancellationToken) ?? new SamlApplicationDocument());
        }

        return node;
    }
}
