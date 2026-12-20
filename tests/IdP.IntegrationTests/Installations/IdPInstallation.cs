// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Installations;

/// <summary>A running container of the identity provider, seen from outside: its pages, its endpoints and its LDAP server.</summary>
public sealed class IdPInstallation : IAsyncDisposable
{
    public const string AdminUserName = "admin";
    public const string AdminPassword = "Admin-123456";
    public const string LdapBaseDn = "dc=idp,dc=test";

    private readonly IContainer _container;
    private readonly Lazy<Task<AdminApi>> _admin;
    private readonly Lazy<Task<OpenIdConnectConfiguration>> _discovery;

    private IdPInstallation(IContainer container, string name)
    {
        _container = container;
        Name = name;
        Address = new UriBuilder(Uri.UriSchemeHttp, container.Hostname, container.GetMappedPublicPort(8080)).Uri;
        Http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = Address };
        _admin = new(() => AdminApi.SignInAsync(this, AdminUserName, AdminPassword));
        _discovery = new(() => OpenIdConnectConfigurationRetriever.GetAsync(Address + ".well-known/openid-configuration", new HttpDocumentRetriever(Http) { RequireHttps = false }, CancellationToken.None));
    }

    /// <summary>The name of the container in its network, which is in the certificate of its LDAP server.</summary>
    public string Name { get; }

    public Uri Address { get; }

    /// <summary>Calls without cookies, as an application does.</summary>
    public HttpClient Http { get; }

    public string LdapCertificatePath => $"/tmp/{Name}.pem";

    public static async Task<IdPInstallation> StartAsync(string image, INetwork network, string name, IVolume? data, IEnumerable<KeyValuePair<string, string>> settings, OpenLdapFixture tools)
    {
        var certificate = TestCertificate.Create(name);
        var builder = new ContainerBuilder(image)
            .WithNetwork(network)
            .WithNetworkAliases(name)
            .WithPortBinding(8080, true)
            .WithEnvironment(settings.ToDictionary())
            .WithEnvironment(new Dictionary<string, string>
            {
                ["IdP__Ldap__Enabled"] = "true",
                ["IdP__Ldap__BaseDn"] = LdapBaseDn,
                ["IdP__Ldap__Certificate__Path"] = "/certs/ldap.pem",
                ["IdP__Ldap__Certificate__KeyPath"] = "/certs/ldap.key",
                ["IdP__Ldap__AllowUsers"] = "true"
            })
            .WithResourceMapping(Encoding.ASCII.GetBytes(certificate.Certificate), "/certs/ldap.pem")
            .WithResourceMapping(Encoding.ASCII.GetBytes(certificate.Key), "/certs/ldap.key")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8080).ForPath("/health"), w => w.WithTimeout(TimeSpan.FromMinutes(2))));
        var container = (data == null ? builder : builder.WithVolumeMount(data, "/data")).Build();
        try
        {
            await container.StartAsync();
        }
        catch (Exception ex)
        {
            var (stdout, stderr) = await container.GetLogsAsync();
            await container.DisposeAsync();
            throw new InvalidOperationException($"{name} did not start:\n{stdout}\n{stderr}", ex);
        }

        var installation = new IdPInstallation(container, name);
        // The tools of OpenLDAP trust the certificate of this LDAP server.
        await tools.CopyAsync(certificate.Certificate, installation.LdapCertificatePath);
        return installation;
    }

    /// <summary>The administration API, as the first administrator.</summary>
    public Task<AdminApi> AdminAsync() => _admin.Value;

    /// <summary>What the discovery document and the key set say, read by the library most .NET applications use.</summary>
    public Task<OpenIdConnectConfiguration> DiscoveryAsync() => _discovery.Value;

    public Browser OpenBrowser() => new(Address);

    public async Task<string> LogAsync()
    {
        var (stdout, stderr) = await _container.GetLogsAsync(ct: TestContext.Current.CancellationToken);
        return stdout + stderr;
    }

    /// <summary>Stops it as <c>docker stop</c> does, with time to finish.</summary>
    public Task StopAsync() => _container.StopAsync(TestContext.Current.CancellationToken);

    /// <summary>Posts a form to an endpoint, with headers such as <c>Authorization</c> or <c>DPoP</c>.</summary>
    public async Task<OAuthResponse> PostAsync(string path, IEnumerable<KeyValuePair<string, string>> form, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Address, path)) { Content = new FormUrlEncodedContent(form) };
        return await SendAsync(request, headers);
    }

    public async Task<OAuthResponse> GetAsync(string path, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Address, path));
        return await SendAsync(request, headers);
    }

    /// <summary>
    /// Checks a JWT with the published keys: the signature, the issuer, the lifetime, the audience and the type. Answers its claims.
    /// </summary>
    public async Task<JsonWebToken> ValidateAsync(string? jwt, string audience, string type)
    {
        Assert.NotNull(jwt);
        var discovery = await DiscoveryAsync();
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(jwt, new TokenValidationParameters
        {
            ValidIssuer = discovery.Issuer,
            ValidAudience = audience,
            ValidTypes = [type],
            IssuerSigningKeys = discovery.SigningKeys,
            ClockSkew = TimeSpan.FromSeconds(5)
        });
        Assert.True(result.IsValid, result.Exception?.Message);
        return (JsonWebToken)result.SecurityToken;
    }

    public async ValueTask DisposeAsync()
    {
        if (_admin.IsValueCreated && _admin.Value.IsCompletedSuccessfully)
        {
            (await _admin.Value).Dispose();
        }

        Http.Dispose();
        await _container.DisposeAsync();
    }

    private async Task<OAuthResponse> SendAsync(HttpRequestMessage request, (string Name, string Value)[] headers)
    {
        foreach (var (name, value) in headers)
        {
            request.Headers.Add(name, value);
        }

        using var response = await Http.SendAsync(request, TestContext.Current.CancellationToken);
        return await OAuthResponse.ReadAsync(response);
    }
}
