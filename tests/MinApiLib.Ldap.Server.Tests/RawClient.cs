// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

/// <summary>A client that can send what the real one never would.</summary>
public sealed class RawClient : IDisposable
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private readonly List<byte> _received = [];
    private int _id;

    public RawClient(int port)
    {
        _client = new TcpClient("localhost", port);
        _stream = _client.GetStream();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Sends a request and answers its response, without the entries of a search.</summary>
    public Task<LdapMessage> AskAsync(LdapOperation operation, params LdapControl[] controls) => AskBytesAsync(LdapCodec.Encode(new(++_id, operation, controls)));

    public async Task<LdapMessage> AskBytesAsync(byte[] request)
    {
        await _stream.WriteAsync(request, Ct);
        while (true)
        {
            var message = await ReadAsync();
            if (message.Operation is not LdapSearchEntry)
            {
                return message;
            }
        }
    }

    public async Task<LdapMessage> ReadAsync()
    {
        var buffer = new byte[4096];
        while (true)
        {
            var sequence = new System.Buffers.ReadOnlySequence<byte>(_received.ToArray());
            var length = sequence.Length;
            if (LdapCodec.TryTake(ref sequence, int.MaxValue, out var message))
            {
                _received.RemoveRange(0, (int)(length - sequence.Length));
                return LdapCodec.Decode(message);
            }

            var read = await _stream.ReadAsync(buffer, Ct).AsTask().WaitAsync(TimeSpan.FromSeconds(10), Ct);
            Assert.NotEqual(0, read);
            _received.AddRange(buffer[..read]);
        }
    }

    public async Task<bool> IsClosedAsync()
    {
        try
        {
            return await _stream.ReadAsync(new byte[1], Ct).AsTask().WaitAsync(TimeSpan.FromSeconds(10), Ct) == 0;
        }
        catch (IOException)
        {
            return true;
        }
    }

    public void Dispose() => _client.Dispose();
}
