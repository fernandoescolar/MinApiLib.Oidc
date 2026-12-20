// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

[assembly: AssemblyFixture(typeof(IdP.IntegrationTests.Installations.InstallationsFixture))]

namespace IdP.IntegrationTests.Installations;

/// <summary>
/// A network with an installation of the identity provider for each database, an OpenLDAP server and an application of
/// the host that gets the logout notifications. The image is built once, and an installation starts with the first
/// test that asks for it.
/// </summary>
public sealed class InstallationsFixture : IAsyncLifetime
{
    private readonly INetwork _network;
    private readonly Dictionary<Database, Lazy<Task<DatabaseServer>>> _servers;
    private readonly Dictionary<Database, Lazy<Task<IdPInstallation>>> _installations;
    private string _image = default!;

    public InstallationsFixture()
    {
        _network = new NetworkBuilder().Build();
        Directory = new OpenLdapFixture { Network = _network };
        _servers = Enum.GetValues<Database>().ToDictionary(d => d, d => new Lazy<Task<DatabaseServer>>(() => DatabaseServer.StartAsync(d, _network)));
        _installations = Enum.GetValues<Database>().ToDictionary(d => d, d => new Lazy<Task<IdPInstallation>>(() => InstallAsync(d, d.ToString().ToLowerInvariant(), null, new()
        {
            ["IdP__Admin__Password"] = IdPInstallation.AdminPassword,
            ["IdP__Admin__Email"] = "admin@example.test",
            ["IdP__SigningAlgorithms__0"] = "RS256",
            ["IdP__SigningAlgorithms__1"] = "ML-DSA-65"
        })));
    }

    /// <summary>The LDAP directory of the company, with its users.</summary>
    public OpenLdapFixture Directory { get; }

    /// <summary>Gets the back-channel logout notifications.</summary>
    public LogoutReceiver Logouts { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _network.CreateAsync();
        await Logouts.StartAsync();
        // Through a tunnel: the firewall of the host can refuse what comes from a container. The containers started later can use it.
        await TestcontainersSettings.ExposeHostPortsAsync((ushort)Logouts.Port);
        var image = IdPImage.GetAsync();
        await Task.WhenAll(image, Directory.InitializeAsync().AsTask());
        _image = await image;
    }

    /// <summary>The installation on that database that the tests share.</summary>
    public Task<IdPInstallation> GetAsync(Database database) => _installations[database].Value;

    /// <summary>Starts an installation with its own database. With SQLite, the volume keeps the file.</summary>
    public async Task<IdPInstallation> InstallAsync(Database database, string name, IVolume? data, Dictionary<string, string> settings)
    {
        var server = await _servers[database].Value;
        return await IdPInstallation.StartAsync(_image, _network, "idp-" + name, data, [.. server.Settings("idp_" + name), .. SeededClient.Settings(), .. settings], Directory);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var installation in _installations.Values.Where(i => i.IsValueCreated && i.Value.IsCompletedSuccessfully))
        {
            await (await installation.Value).DisposeAsync();
        }

        foreach (var server in _servers.Values.Where(s => s.IsValueCreated && s.Value.IsCompletedSuccessfully))
        {
            await (await server.Value).DisposeAsync();
        }

        await Directory.DisposeAsync();
        await Logouts.DisposeAsync();
        await _network.DisposeAsync();
    }
}
