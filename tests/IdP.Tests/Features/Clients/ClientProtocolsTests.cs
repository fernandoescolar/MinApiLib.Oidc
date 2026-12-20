// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class ClientProtocolsTests(IdPFixture fixture)
{
    [Fact]
    public async Task A_client_of_saml_keeps_its_settings_and_nothing_of_oauth()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("saml");
        var body = Saml.SamlApp.Body(clientId);
        body["allowedGrantTypes"] = new JsonArray("client_credentials");
        body["allowedScopes"] = new JsonArray("OidcServerApi");
        body["redirectUris"] = new JsonArray("https://evil.example.com");

        var created = await admin.PostJson("/api/admin/clients", body);
        Assert.True(created.StatusCode == HttpStatusCode.Created, await created.Text());
        var client = await admin.GetJson("/api/admin/clients/" + clientId);

        Assert.Equal("saml2p", client.GetProperty("protocolType").GetString());
        Assert.Empty(client.GetProperty("allowedGrantTypes").EnumerateArray());
        Assert.Empty(client.GetProperty("allowedScopes").EnumerateArray());
        Assert.Empty(client.GetProperty("redirectUris").EnumerateArray());
        Assert.Empty(client.GetProperty("secrets").EnumerateArray());
        Assert.Equal(2, client.GetProperty("saml").GetProperty("consumerServices").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostRawJson($"/api/admin/clients/{clientId}/secrets", "{}")).StatusCode);
        var listed = (await admin.GetJson("/api/admin/clients?q=" + clientId)).GetProperty("items")[0];
        Assert.Equal("saml2p", listed.GetProperty("protocolType").GetString());

        // It goes whole, so its entity ID is free.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.Delete("/api/admin/clients/" + clientId)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/clients", Saml.SamlApp.Body(clientId))).StatusCode);
    }

    [Fact]
    public async Task The_settings_of_saml_can_change_but_not_the_protocol()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await Saml.SamlApp.CreateAsync(admin);
        var path = "/api/admin/clients/" + app.ClientId;

        // As the console does: what it read, with changes.
        var client = JsonNode.Parse(await (await admin.Get(path)).Text())!.AsObject();
        client["clientName"] = "Changed";
        client["saml"]!["userId"] = "email";
        client["saml"]!["logoutUrl"] = "";
        var saved = await admin.PutJson(path, client);
        Assert.True(saved.StatusCode == HttpStatusCode.OK, await saved.Text());
        var after = await admin.GetJson(path);
        Assert.Equal("Changed", after.GetProperty("clientName").GetString());
        Assert.Equal("email", after.GetProperty("saml").GetProperty("userId").GetString());
        Assert.Equal(JsonValueKind.Null, after.GetProperty("saml").GetProperty("logoutUrl").ValueKind);

        client["protocolType"] = "oidc";
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutJson(path, client)).StatusCode);
        var (oidc, _) = await ClientTestData.CreateClientAsync(admin);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutJson("/api/admin/clients/" + oidc, Saml.SamlApp.Body(oidc))).StatusCode);
    }

    [Theory]
    [InlineData("entityId", "\"\"")]
    [InlineData("consumerServices", "[]")]
    [InlineData("consumerServices", "[{\"url\":\"javascript:alert(1)\",\"index\":0}]")]
    [InlineData("consumerServices", "[{\"url\":\"https://a.example.com\",\"index\":0},{\"url\":\"https://b.example.com\",\"index\":0}]")]
    [InlineData("logoutUrl", "\"javascript:alert(1)\"")]
    [InlineData("logoutResponseUrl", "\"ftp://a.example.com\"")]
    [InlineData("assertionLifetime", "86400")]
    [InlineData("signingCertificates", "[\"bm8=\"]")]
    [InlineData("encryptionCertificate", "\"no\"")]
    [InlineData("encryptAssertions", "true")]
    [InlineData("userId", "\"password\"")]
    [InlineData("attributes", "[{\"claim\":\"\",\"name\":\"x\"}]")]
    public async Task Returns_400_when_a_setting_of_saml_is_not_valid(string setting, string value)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("saml");

        var response = await admin.PostJson("/api/admin/clients", Saml.SamlApp.Body(clientId, saml => saml[setting] = JsonNode.Parse(value)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Get("/api/admin/clients/" + clientId)).StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_settings_are_missing_the_key_is_weak_or_the_entity_id_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await Saml.SamlApp.CreateAsync(admin);
        using var weak = Saml.SamlApp.NewCertificate(1024);
        var missing = Saml.SamlApp.Body(TestData.NewName("saml"));
        missing.Remove("saml");

        var responses = new[]
        {
            await admin.PostJson("/api/admin/clients", missing),
            await admin.PostJson("/api/admin/clients", Saml.SamlApp.Body(TestData.NewName("saml"), saml => saml["signingCertificates"] = new JsonArray(Convert.ToBase64String(weak.RawData)))),
            await admin.PostJson("/api/admin/clients", Saml.SamlApp.Body(TestData.NewName("saml"), saml => saml["entityId"] = app.EntityId)),
            await admin.PostJson("/api/admin/clients", Saml.SamlApp.Body(TestData.NewName("saml"), saml => { saml["signingCertificates"] = new JsonArray(); saml["requireSignedRequests"] = true; })),
            await admin.PostJson("/api/admin/clients", new { clientId = TestData.NewName("app"), protocolType = "wsfed" })
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
    }

    [Fact]
    public async Task A_client_of_oauth_gets_access_tokens_and_cannot_have_the_scope_openid()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("oauth");
        var body = new { clientId, protocolType = "oauth", requireOAuth21 = true, allowedGrantTypes = new[] { "client_credentials" }, allowedScopes = new[] { "orders.read" } };

        var created = await admin.PostJson("/api/admin/clients", body);
        Assert.True(created.StatusCode == HttpStatusCode.Created, await created.Text());
        using var machine = fixture.Factory.CreateClient();
        var token = await machine.PostForm("/connect/token", new()
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_secret"] = (await created.Json()).GetProperty("clientSecret").GetString()!,
            ["scope"] = "orders.read"
        });
        Assert.Equal(HttpStatusCode.OK, token.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutJson("/api/admin/clients/" + clientId, new
        {
            protocolType = "oauth",
            allowedGrantTypes = new[] { "client_credentials" },
            allowedScopes = new[] { "openid" }
        })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutJson("/api/admin/clients/" + clientId, new
        {
            protocolType = "oauth",
            requireOAuth21 = true,
            allowResourceOwnerPasswordFlow = true,
            allowedGrantTypes = new[] { "password" },
            allowedScopes = new[] { "orders.read" }
        })).StatusCode);
    }
}
