// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Features.Tokens;

/// <summary>The JWT bearer grant is off by default: its grant type is free for an extension grant of the host.</summary>
public sealed class JwtBearerGrantDisabledTests : IDisposable
{
    private readonly OidcServerPipeline _pipeline = new();

    public JwtBearerGrantDisabledTests()
    {
        _pipeline.Users.Add(new TestUser { SubjectId = "bob", Username = "bob" });
        _pipeline.ApiScopes.Add(new ApiScope("api"));
        _pipeline.Clients.Add(new Client
        {
            ClientId = "client",
            ClientSecrets = { new Secret("secret".Sha256()) },
            AllowedGrantTypes = { GrantType.JwtBearer },
            AllowedScopes = { "api" }
        });
    }

    [Fact]
    public async Task The_grant_is_not_supported()
    {
        _pipeline.Initialize();

        Assert.Equal("unsupported_grant_type", (await RequestAsync()).GetProperty("error").GetString());
        var discovery = await _pipeline.BackChannelClient.GetStringAsync(OidcServerPipeline.DiscoveryEndpoint, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(GrantType.JwtBearer, discovery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_extension_grant_of_the_host_answers()
    {
        _pipeline.OnPostConfigureServices += services => services.AddTransient<IExtensionGrantValidator, HostGrant>();
        _pipeline.Initialize();

        var response = await RequestAsync();
        Assert.True(response.TryGetProperty("access_token", out _), response.ToString());
    }

    [Fact]
    public async Task A_client_with_the_grant_needs_a_secret()
    {
        var validator = new DefaultClientConfigurationValidator(new OidcServerOptions());
        var client = _pipeline.Clients.Single();

        var context = new ClientConfigurationValidationContext(client);
        await validator.ValidateAsync(context);
        Assert.True(context.IsValid, context.ErrorMessage);

        client.RequireClientSecret = false;
        context = new ClientConfigurationValidationContext(client);
        await validator.ValidateAsync(context);
        Assert.False(context.IsValid);
        Assert.Contains("JWT bearer", context.ErrorMessage, StringComparison.Ordinal);
    }

    public void Dispose() => _pipeline.Dispose();

    private async Task<JsonElement> RequestAsync()
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = GrantType.JwtBearer,
            ["client_id"] = "client",
            ["client_secret"] = "secret",
            ["scope"] = "api",
            ["assertion"] = "anything"
        });
        var response = await _pipeline.BackChannelClient.PostAsync(OidcServerPipeline.TokenEndpoint, form, TestContext.Current.CancellationToken);
        return JsonElement.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private sealed class HostGrant : IExtensionGrantValidator
    {
        public string GrantType => MinApiLib.Oidc.Server.Core.Models.GrantType.JwtBearer;

        public Task ValidateAsync(ExtensionGrantValidationContext context)
        {
            context.Result = new GrantValidationResult("bob", GrantType);
            return Task.CompletedTask;
        }
    }
}
