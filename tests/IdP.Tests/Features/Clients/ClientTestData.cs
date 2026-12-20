// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

/// <summary>What the client tests create through the API before they act.</summary>
internal static class ClientTestData
{
    public const string RedirectUri = "https://app.example.com/signin-oidc";

    /// <summary>A confidential code flow client with its initial secret; answers its id and the client as created.</summary>
    public static async Task<(string ClientId, JsonElement Client)> CreateClientAsync(HttpClient admin, string? clientName = null)
    {
        var clientId = TestData.NewName("app");
        var response = await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            clientName = clientName ?? "App " + clientId,
            allowedGrantTypes = new[] { "authorization_code" },
            redirectUris = new[] { RedirectUri },
            allowedScopes = new[] { "openid", "profile" }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (clientId, await response.Json());
    }
}
