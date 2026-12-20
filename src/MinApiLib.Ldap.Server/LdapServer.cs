// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>
/// The server. It listens on its own ports, with the socket transport of Kestrel, so the addresses of the web server do not
/// change.
/// </summary>
public sealed class LdapServer(IOptions<LdapServerOptions> options, IServiceScopeFactory scopes, ILoggerFactory loggers) : IHostedService, IAsyncDisposable
{
    private readonly ILogger _logger = loggers.CreateLogger<LdapServer>();
    private readonly CancellationTokenSource _stopping = new();
    private readonly Lock _lock = new();
    private readonly List<IConnectionListener> _listeners = [];
    private readonly List<Task> _accepting = [];
    private readonly ConcurrentDictionary<string, Task> _connections = new(StringComparer.Ordinal);
    private Task? _stop;

    /// <summary>The port it listens on in clear, or null when it does not.</summary>
    public int? Port { get; private set; }

    /// <summary>The port it listens on with TLS, or null when it does not.</summary>
    public int? TlsPort { get; private set; }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!DistinguishedName.TryParse(settings.BaseDn, out var name) || name.Names.Count == 0)
        {
            throw new InvalidOperationException($"The base of the LDAP server, '{settings.BaseDn}', is not a distinguished name.");
        }

        if (settings.TlsPort != null && settings.Certificate?.Invoke() == null)
        {
            throw new InvalidOperationException("The TLS port of the LDAP server needs a certificate.");
        }

        if (settings.AllowPasswordsInClear && settings.Port != null)
        {
            _logger.PasswordsInClear();
        }

        Port = await ListenAsync(settings, settings.Port, tls: false, cancellationToken);
        TlsPort = await ListenAsync(settings, settings.TlsPort, tls: true, cancellationToken);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        // A host can be stopped twice at once, by its application and by whoever disposes it: both wait for the same stop.
        lock (_lock)
        {
            return _stop ??= StopOnceAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        // A host that fails to start disposes it without stopping it.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await StopAsync(timeout.Token);
        _stopping.Dispose();
    }

    private async Task StopOnceAsync(CancellationToken cancellationToken)
    {
        foreach (var listener in _listeners)
        {
            await listener.UnbindAsync(cancellationToken);
        }

        await _stopping.CancelAsync();
        await Task.WhenAll([.. _accepting, .. _connections.Values]).WaitAsync(cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        foreach (var listener in _listeners)
        {
            await listener.DisposeAsync();
        }
    }

    private async Task<int?> ListenAsync(LdapServerOptions settings, int? port, bool tls, CancellationToken cancellationToken)
    {
        if (port == null)
        {
            return null;
        }

        var address = settings.Address ?? (Socket.OSSupportsIPv6 ? IPAddress.IPv6Any : IPAddress.Any);
        var transport = new SocketTransportFactory(Options.Create(new SocketTransportOptions()), loggers);
        var listener = await transport.BindAsync(new IPEndPoint(address, port.Value), cancellationToken);
        _listeners.Add(listener);
        _logger.Listening(listener.EndPoint, tls);
        _accepting.Add(AcceptAsync(listener, settings, tls));
        return ((IPEndPoint)listener.EndPoint).Port;
    }

    private async Task AcceptAsync(IConnectionListener listener, LdapServerOptions settings, bool tls)
    {
        try
        {
            while (await listener.AcceptAsync(_stopping.Token) is { } connection)
            {
                if (_connections.Count >= settings.MaxConnections)
                {
                    _logger.TooManyConnections(connection.RemoteEndPoint, _connections.Count);
                    await connection.DisposeAsync();
                    continue;
                }

                // It does not run here, not even until its first wait: a slow client would stop the others.
                var id = connection.ConnectionId;
                var running = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _connections[id] = running.Task;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await ServeAsync(connection, settings, tls);
                    }
                    finally
                    {
                        _connections.TryRemove(id, out var _);
                        running.SetResult();
                    }
                });
            }
        }
        catch (OperationCanceledException)
        {
            // The server is stopping.
        }
        catch (Exception ex)
        {
            _logger.AcceptFailed(ex, listener.EndPoint);
        }
    }

    private async Task ServeAsync(ConnectionContext connection, LdapServerOptions settings, bool tls)
    {
        try
        {
            using var ending = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token, connection.ConnectionClosed);
            await using var conversation = new LdapConnection(connection, tls, settings, scopes, _logger);
            await conversation.RunAsync(ending.Token);
        }
        catch (Exception ex)
        {
            _logger.RequestFailed(ex);
        }
    }
}
