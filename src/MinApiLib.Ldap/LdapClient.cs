// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>
/// A connection to an LDAP server. It does one operation at a time and is not safe for concurrent use. After an operation
/// is cancelled or times out, dispose it.
/// </summary>
public sealed class LdapClient : IAsyncDisposable
{
    private readonly LdapClientOptions _options;
    private Stream _stream;
    private PipeReader _reader;
    private int _lastId;

    private LdapClient(LdapClientOptions options, Stream stream)
    {
        _options = options;
        _stream = stream;
        _reader = PipeReader.Create(stream, new StreamPipeReaderOptions(leaveOpen: true));
    }

    /// <summary>Connects, with TLS when the options ask for it.</summary>
    /// <param name="options">Where and how.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <exception cref="LdapException">The server could not be reached, or its certificate is not trusted.</exception>
    public static async Task<LdapClient> ConnectAsync(LdapClientOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var port = options.Port > 0 ? options.Port : options.Security == LdapSecurity.Ldaps ? 636 : 389;
        var client = await GuardAsync(options, $"Could not connect to {options.Host}:{port}.", async ct =>
        {
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(options.Host, port, ct).ConfigureAwait(false);
                return new LdapClient(options, new NetworkStream(socket, ownsSocket: true));
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }, cancellationToken).ConfigureAwait(false);

        try
        {
            if (options.Security == LdapSecurity.StartTls)
            {
                var id = await client.SendAsync(new LdapExtendedRequest(LdapOids.StartTls), [], cancellationToken).ConfigureAwait(false);
                var response = await client.ReceiveAsync<LdapExtendedResponse>(id, cancellationToken).ConfigureAwait(false);
                response.Operation.Result.EnsureSuccess();
            }

            if (options.Security != LdapSecurity.None)
            {
                await client.SecureAsync(cancellationToken).ConfigureAwait(false);
            }

            return client;
        }
        catch
        {
            await client.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Authenticates the connection with the name and the password of an entry.</summary>
    /// <param name="dn">The distinguished name.</param>
    /// <param name="password">
    /// The password. It cannot be empty: servers take that as an anonymous bind and answer that it is right.
    /// </param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <exception cref="LdapException">
    /// The server refused it; <see cref="LdapResultCode.InvalidCredentials"/> when the name or the password is wrong.
    /// </exception>
    public async Task BindAsync(string dn, string password, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dn);
        ArgumentException.ThrowIfNullOrEmpty(password);
        var id = await SendAsync(new LdapBindRequest(3, dn, Encoding.UTF8.GetBytes(password)), [], cancellationToken).ConfigureAwait(false);
        var response = await ReceiveAsync<LdapBindResponse>(id, cancellationToken).ConfigureAwait(false);
        response.Operation.Result.EnsureSuccess();
    }

    /// <summary>Searches, asking for the pages as they are read. References to other servers are ignored.</summary>
    /// <param name="search">The search.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <exception cref="LdapException">The server refused it or the connection was lost.</exception>
    public async IAsyncEnumerable<LdapEntry> SearchAsync(LdapSearch search, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(search);
        var request = new LdapSearchRequest(search.BaseDn, search.Scope, search.SizeLimit, 0, TypesOnly: false, search.Filter, search.Attributes);
        byte[] cookie = [];
        var returned = 0;
        do
        {
            LdapControl[] controls = search.PageSize > 0 ? [LdapControl.PagedResults(search.PageSize, cookie)] : [];
            var id = await SendAsync(request, controls, cancellationToken).ConfigureAwait(false);
            while (true)
            {
                var message = await ReceiveAsync(id, cancellationToken).ConfigureAwait(false);
                if (message.Operation is LdapSearchEntry found)
                {
                    yield return found.Entry;
                    if (++returned == search.SizeLimit)
                    {
                        // What is left of this answer is skipped by its number.
                        yield break;
                    }
                }
                else if (message.Operation is LdapSearchDone done)
                {
                    if (done.Result.Code == LdapResultCode.SizeLimitExceeded && search.SizeLimit > 0)
                    {
                        yield break;
                    }

                    done.Result.EnsureSuccess();
                    cookie = message.Controls.FirstOrDefault(c => c.Oid == LdapOids.PagedResults)?.ReadPagedResults().Cookie ?? [];
                    break;
                }
                else if (message.Operation is not LdapSearchReference)
                {
                    throw Unexpected(message.Operation);
                }
            }
        }
        while (cookie.Length > 0);
    }

    /// <summary>Says goodbye to the server and closes the connection.</summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await _stream.WriteAsync(LdapCodec.Encode(new LdapMessage(++_lastId, new LdapUnbindRequest())), timeout.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or AuthenticationException or OperationCanceledException or ObjectDisposedException or InvalidOperationException)
        {
            // The connection was already lost, or its certificate was refused.
        }

        await _reader.CompleteAsync().ConfigureAwait(false);
        await _stream.DisposeAsync().ConfigureAwait(false);
    }

    private async Task SecureAsync(CancellationToken cancellationToken)
    {
        // Anything that came in clear after the answer to StartTLS could be from somebody in between.
        if (_reader.TryRead(out var read) && !read.Buffer.IsEmpty)
        {
            throw new LdapException(LdapResultCode.ProtocolError, "The server sent data before the connection was encrypted.");
        }

        await _reader.CompleteAsync().ConfigureAwait(false);
        var tls = new SslStream(_stream, leaveInnerStreamOpen: false);
        _stream = tls;
        _reader = PipeReader.Create(tls, new StreamPipeReaderOptions(leaveOpen: true));
        var authentication = new SslClientAuthenticationOptions { TargetHost = _options.Host };
        if (_options.TrustedCertificates is { Count: > 0 } trusted)
        {
            authentication.CertificateChainPolicy = new X509ChainPolicy { TrustMode = X509ChainTrustMode.CustomRootTrust, RevocationMode = X509RevocationMode.NoCheck };
            authentication.CertificateChainPolicy.CustomTrustStore.AddRange(trusted);
        }

        await GuardAsync(_options, $"The connection to {_options.Host} could not be encrypted.", async ct =>
        {
            await tls.AuthenticateAsClientAsync(authentication, ct).ConfigureAwait(false);
            return true;
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<int> SendAsync(LdapOperation operation, IReadOnlyList<LdapControl> controls, CancellationToken cancellationToken)
    {
        var id = ++_lastId;
        var bytes = LdapCodec.Encode(new LdapMessage(id, operation, controls));
        await GuardAsync(_options, "The connection was lost.", async ct =>
        {
            await _stream.WriteAsync(bytes, ct).ConfigureAwait(false);
            return true;
        }, cancellationToken).ConfigureAwait(false);
        return id;
    }

    private async Task<(T Operation, IReadOnlyList<LdapControl> Controls)> ReceiveAsync<T>(int id, CancellationToken cancellationToken)
        where T : LdapOperation
    {
        var message = await ReceiveAsync(id, cancellationToken).ConfigureAwait(false);
        return message.Operation is T operation ? (operation, message.Controls) : throw Unexpected(message.Operation);
    }

    private Task<LdapMessage> ReceiveAsync(int id, CancellationToken cancellationToken)
        => GuardAsync(_options, "The connection was lost.", async ct =>
        {
            while (true)
            {
                var read = await _reader.ReadAsync(ct).ConfigureAwait(false);
                var buffer = read.Buffer;
                var taken = LdapCodec.TryTake(ref buffer, _options.MaxMessageLength, out var bytes);
                _reader.AdvanceTo(buffer.Start, taken ? buffer.Start : buffer.End);
                if (!taken)
                {
                    if (read.IsCompleted)
                    {
                        throw new LdapException(LdapResultCode.ServerDown, "The server closed the connection.");
                    }

                    continue;
                }

                var message = LdapCodec.Decode(bytes);
                if (message.Id == id)
                {
                    return message;
                }

                if (message is { Id: 0, Operation: LdapExtendedResponse notice })
                {
                    throw new LdapException(notice.Result.Code, "The server closed the connection. " + notice.Result.Message);
                }
            }
        }, cancellationToken);

    /// <summary>Runs a step with the time limit, and turns the failures of the network into an <see cref="LdapException"/>.</summary>
    private static async Task<T> GuardAsync<T>(LdapClientOptions options, string failure, Func<CancellationToken, Task<T>> step, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Timeout);
        try
        {
            return await step(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LdapException(LdapResultCode.Timeout, $"{options.Host} did not answer in {options.Timeout.TotalSeconds:0} seconds.", ex);
        }
        catch (Exception ex) when (ex is IOException or SocketException or AuthenticationException or ObjectDisposedException)
        {
            throw new LdapException(LdapResultCode.ServerDown, $"{failure} {ex.Message}", ex);
        }
    }

    private static LdapException Unexpected(LdapOperation operation)
        => operation is LdapExtendedResponse { Result.Code: not LdapResultCode.Success } response
            ? new LdapException(response.Result.Code, response.Result.Message)
            : new LdapException(LdapResultCode.ProtocolError, $"The server answered with a {operation.GetType().Name}.");
}
