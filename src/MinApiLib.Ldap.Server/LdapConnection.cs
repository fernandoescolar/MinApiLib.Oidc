// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>The conversation with a client. Its requests are answered one by one, in order.</summary>
internal sealed class LdapConnection(ConnectionContext connection, bool tls, LdapServerOptions options, IServiceScopeFactory scopes, ILogger logger) : IAsyncDisposable
{
    private const int MaxPagedSearches = 4;
    private const int FlushLength = 32 * 1024;

    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(15);

    private readonly MemoryStream _pending = new();
    private readonly List<LdapPagedSearch> _searches = [];
    private Stream _stream = new DuplexPipeStream(connection.Transport);
    private PipeReader? _reader;
    private bool _secure;
    private LdapIdentity? _identity;

    private bool CanStartTls => !_secure && options.Certificate?.Invoke() != null;

    /// <summary>Answers requests until the client leaves.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            _reader = PipeReader.Create(_stream, new StreamPipeReaderOptions(leaveOpen: true));
            if (tls && !await SecureAsync(cancellationToken))
            {
                return;
            }

            while (await ReadAsync(cancellationToken) is { } message && await AnswerAsync(message, cancellationToken))
            {
            }
        }
        catch (LdapException ex)
        {
            logger.ConnectionEnded(connection.RemoteEndPoint, ex.Message);
            await SayGoodbyeAsync(ex.ResultCode, "The request is not valid.");
        }
        catch (OperationCanceledException)
        {
            logger.ConnectionEnded(connection.RemoteEndPoint, "cancelled");
            await SayGoodbyeAsync(LdapResultCode.Unavailable, "The connection was idle, or the server is stopping.");
        }
        catch (Exception ex) when (ex is IOException or AuthenticationException or ConnectionAbortedException or InvalidOperationException)
        {
            logger.ConnectionEnded(connection.RemoteEndPoint, ex.Message);
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var search in _searches)
        {
            await search.DisposeAsync();
        }

        if (_reader != null)
        {
            await _reader.CompleteAsync();
        }

        await _stream.DisposeAsync();
        await _pending.DisposeAsync();
        await connection.DisposeAsync();
    }

    private async Task<LdapMessage?> ReadAsync(CancellationToken cancellationToken)
    {
        using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        idle.CancelAfter(options.IdleTimeout);
        while (true)
        {
            var read = await _reader!.ReadAsync(idle.Token);
            var buffer = read.Buffer;
            var taken = LdapCodec.TryTake(ref buffer, options.MaxMessageLength, out var bytes);
            _reader.AdvanceTo(buffer.Start, taken ? buffer.Start : buffer.End);
            if (taken)
            {
                return LdapCodec.Decode(bytes);
            }

            if (read.IsCompleted)
            {
                return null;
            }
        }
    }

    /// <summary>Answers a request; false to end the connection.</summary>
    private async Task<bool> AnswerAsync(LdapMessage message, CancellationToken cancellationToken)
    {
        if (message.Operation is LdapUnbindRequest)
        {
            return false;
        }

        if (message.Operation is LdapAbandonRequest)
        {
            // What it wants to stop has already been answered.
            return true;
        }

        if (message.Controls.Any(c => c.Critical && !(c.Oid == LdapOids.PagedResults && message.Operation is LdapSearchRequest)))
        {
            await RefuseAsync(message, new(LdapResultCode.UnavailableCriticalExtension), cancellationToken);
            return true;
        }

        switch (message.Operation)
        {
            case LdapBindRequest bind:
                var result = await BindAsync(bind, cancellationToken);
                await SendAsync(new(message.Id, new LdapBindResponse(result)), cancellationToken);
                return true;

            case LdapSearchRequest search:
                await SearchAsync(message, search, cancellationToken);
                return true;

            case LdapExtendedRequest { Oid: LdapOids.StartTls }:
                return await StartTlsAsync(message, cancellationToken);

            case LdapExtendedRequest { Oid: LdapOids.WhoAmI }:
                var identity = _identity == null ? string.Empty : "dn:" + _identity.Dn;
                await SendAsync(new(message.Id, new LdapExtendedResponse(LdapResult.Success, null, Encoding.UTF8.GetBytes(identity))), cancellationToken);
                return true;

            case LdapExtendedRequest:
                await RefuseAsync(message, new(LdapResultCode.ProtocolError, Message: "The operation is not supported."), cancellationToken);
                return true;

            case LdapUpdateRequest:
                await RefuseAsync(message, new(LdapResultCode.UnwillingToPerform, Message: "The directory is read-only."), cancellationToken);
                return true;

            default:
                throw new LdapException(LdapResultCode.ProtocolError, "It is not a request.");
        }
    }

    private async Task<LdapResult> BindAsync(LdapBindRequest request, CancellationToken cancellationToken)
    {
        // Whatever happens, the connection is no longer who it was.
        _identity = null;
        await ForgetSearchesAsync();
        if (request.Version != 3)
        {
            return new(LdapResultCode.ProtocolError, Message: "Only LDAPv3 is supported.");
        }

        if (request.Password is not { } bytes)
        {
            return new(LdapResultCode.AuthMethodNotSupported, Message: "Only the simple authentication is supported.");
        }

        if (bytes.IsEmpty)
        {
            // Programs that forget to check an empty password would let anybody in if it were an anonymous bind.
            return request.Dn.Length == 0
                ? LdapResult.Success
                : new(LdapResultCode.UnwillingToPerform, Message: "The password is empty.");
        }

        if (!_secure && !options.AllowPasswordsInClear)
        {
            return new(LdapResultCode.ConfidentialityRequired, Message: "Use TLS.");
        }

        var address = (connection.RemoteEndPoint as IPEndPoint)?.Address;
        LdapResult result;
        try
        {
            var credentials = new LdapCredentials(DistinguishedName.Parse(request.Dn), Encoding.UTF8.GetString(bytes.Span), address);
            await using var scope = scopes.CreateAsyncScope();
            _identity = credentials.Dn.Names.Count == 0 ? null : await scope.ServiceProvider.GetRequiredService<ILdapAuthenticator>().AuthenticateAsync(credentials, cancellationToken);
            result = _identity == null ? new(LdapResultCode.InvalidCredentials) : LdapResult.Success;
        }
        catch (LdapException ex)
        {
            result = new(ex.ResultCode);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.RequestFailed(ex);
            result = new(LdapResultCode.Other);
        }

        if (result.Code != LdapResultCode.Success)
        {
            logger.BindRefused(address, request.Dn, result.Code);
        }

        return result;
    }

    private async Task<bool> StartTlsAsync(LdapMessage message, CancellationToken cancellationToken)
    {
        if (_secure || options.Certificate?.Invoke() == null)
        {
            var refusal = _secure ? new LdapResult(LdapResultCode.OperationsError, Message: "The connection is already encrypted.") : new LdapResult(LdapResultCode.Unavailable, Message: "The server has no certificate.");
            await SendAsync(new(message.Id, new LdapExtendedResponse(refusal, LdapOids.StartTls)), cancellationToken);
            return true;
        }

        // What came in clear after the request could be from somebody in between.
        if (_reader!.TryRead(out var read) && !read.Buffer.IsEmpty)
        {
            throw new LdapException(LdapResultCode.ProtocolError, "There was data after StartTLS.");
        }

        await SendAsync(new(message.Id, new LdapExtendedResponse(LdapResult.Success, LdapOids.StartTls)), cancellationToken);
        _identity = null;
        await ForgetSearchesAsync();
        return await SecureAsync(cancellationToken);
    }

    private async Task<bool> SecureAsync(CancellationToken cancellationToken)
    {
        if (options.Certificate?.Invoke() is not { } certificate)
        {
            return false;
        }

        await _reader!.CompleteAsync();
        var secure = new SslStream(_stream, leaveInnerStreamOpen: false);
        _stream = secure;
        _reader = PipeReader.Create(secure, new StreamPipeReaderOptions(leaveOpen: true));
        using var handshake = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        handshake.CancelAfter(HandshakeTimeout);
        try
        {
            await secure.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificateContext = certificate }, handshake.Token);
        }
        catch (Exception ex) when (ex is IOException or AuthenticationException or OperationCanceledException)
        {
            // There is nobody to say goodbye to: the client does not understand us.
            logger.ConnectionEnded(connection.RemoteEndPoint, "The TLS handshake failed. " + ex.Message);
            return false;
        }

        _secure = true;
        return true;
    }

    private async Task SearchAsync(LdapMessage message, LdapSearchRequest request, CancellationToken cancellationToken)
    {
        LdapPagedSearch? search = null;
        LdapResult result;
        byte[]? next = null;
        var paging = message.Controls.FirstOrDefault(c => c.Oid == LdapOids.PagedResults);
        try
        {
            await CheckIdentityAsync(cancellationToken);
            var (size, cookie) = paging?.ReadPagedResults() ?? (0, []);
            search = cookie.Length == 0 ? Start(request) : Resume(request, cookie);
            next = [];
            if (cookie.Length > 0 && size == 0)
            {
                // The client does not want the rest.
                result = LdapResult.Success;
            }
            else
            {
                var limit = paging != null && size > 0 ? Math.Min(size, options.MaxPageSize) : options.MaxPageSize;
                var (code, more) = await SendPageAsync(message.Id, request, search, limit, paging != null, cancellationToken);
                result = new(code);
                if (more)
                {
                    next = search.Cookie;
                    await KeepAsync(search);
                    search = null;
                }
            }
        }
        catch (LdapException ex)
        {
            result = new(ex.ResultCode);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            result = new(LdapResultCode.TimeLimitExceeded);
        }
        catch (Exception ex) when (ex is not (OperationCanceledException or IOException or ConnectionAbortedException))
        {
            logger.RequestFailed(ex);
            result = new(LdapResultCode.Other);
        }
        finally
        {
            if (search != null)
            {
                await search.DisposeAsync();
            }
        }

        LdapControl[] controls = paging != null && next != null ? [LdapControl.PagedResults(0, next)] : [];
        await SendAsync(new(message.Id, new LdapSearchDone(result), controls), cancellationToken);
    }

    private async Task CheckIdentityAsync(CancellationToken cancellationToken)
    {
        if (_identity == null)
        {
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        if (!await scope.ServiceProvider.GetRequiredService<ILdapAuthenticator>().IsValidAsync(_identity, cancellationToken))
        {
            _identity = null;
            await ForgetSearchesAsync();
        }
    }

    private LdapPagedSearch Start(LdapSearchRequest request)
    {
        var scope = scopes.CreateAsyncScope();
        var tree = new LdapTree(options.BaseDn, scope.ServiceProvider.GetServices<ILdapContainer>().ToList());
        var (identity, canStartTls) = (_identity, CanStartTls);
        return new LdapPagedSearch(scope, request, ct => tree.SearchAsync(request, identity, canStartTls, ct));
    }

    private LdapPagedSearch Resume(LdapSearchRequest request, byte[] cookie)
    {
        var search = _searches.Find(s => s.Cookie.AsSpan().SequenceEqual(cookie) && s.IsFor(request))
            ?? throw new LdapException(LdapResultCode.UnwillingToPerform, "The search does not exist any more.");
        _searches.Remove(search);
        return search;
    }

    private async Task KeepAsync(LdapPagedSearch search)
    {
        _searches.Add(search);
        if (_searches.Count > MaxPagedSearches)
        {
            var oldest = _searches[0];
            _searches.RemoveAt(0);
            await oldest.DisposeAsync();
        }
    }

    private async Task ForgetSearchesAsync()
    {
        foreach (var search in _searches)
        {
            await search.DisposeAsync();
        }

        _searches.Clear();
    }

    private async Task<(LdapResultCode Code, bool More)> SendPageAsync(int id, LdapSearchRequest request, LdapPagedSearch search, int limit, bool paged, CancellationToken cancellationToken)
    {
        var timeout = request.TimeLimit > 0 && request.TimeLimit < options.SearchTimeout.TotalSeconds ? TimeSpan.FromSeconds(request.TimeLimit) : options.SearchTimeout;
        search.SetTimeout(timeout);
        for (var count = 0; ; count++)
        {
            if (count == limit && paged)
            {
                search.SetTimeout(null);
                return (LdapResultCode.Success, true);
            }

            if (!await search.MoveNextAsync(cancellationToken))
            {
                return (LdapResultCode.Success, false);
            }

            if (count == limit || (request.SizeLimit > 0 && search.Sent == request.SizeLimit))
            {
                return (LdapResultCode.SizeLimitExceeded, false);
            }

            search.Sent++;
            Write(new(id, new LdapSearchEntry(LdapAttributes.Select(search.Current, request.Attributes, request.TypesOnly))));
            if (_pending.Length >= FlushLength)
            {
                await FlushAsync(cancellationToken);
            }
        }
    }

    private Task RefuseAsync(LdapMessage message, LdapResult result, CancellationToken cancellationToken)
    {
        LdapOperation response = message.Operation switch
        {
            LdapBindRequest => new LdapBindResponse(result),
            LdapSearchRequest => new LdapSearchDone(result),
            LdapUpdateRequest update => new LdapUpdateResponse(update.Kind, result),
            LdapExtendedRequest => new LdapExtendedResponse(result),
            _ => throw new LdapException(LdapResultCode.ProtocolError, "It is not a request.")
        };
        return SendAsync(new(message.Id, response), cancellationToken);
    }

    private async Task SayGoodbyeAsync(LdapResultCode code, string message)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await SendAsync(new(0, new LdapExtendedResponse(new(code, Message: message), LdapOids.NoticeOfDisconnection)), timeout.Token);
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or ConnectionAbortedException or InvalidOperationException)
        {
            // The client is already gone.
        }
    }

    private Task SendAsync(LdapMessage message, CancellationToken cancellationToken)
    {
        Write(message);
        return FlushAsync(cancellationToken);
    }

    private void Write(LdapMessage message) => _pending.Write(LdapCodec.Encode(message));

    private async Task FlushAsync(CancellationToken cancellationToken)
    {
        // A client that does not read cannot keep the connection for ever.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.IdleTimeout);
        await _stream.WriteAsync(_pending.GetBuffer().AsMemory(0, (int)_pending.Length), timeout.Token);
        await _stream.FlushAsync(timeout.Token);
        _pending.SetLength(0);
    }
}
