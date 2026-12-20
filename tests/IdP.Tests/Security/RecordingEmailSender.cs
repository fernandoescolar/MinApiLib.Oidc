// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>Keeps the e-mails instead of sending them.</summary>
internal sealed class RecordingEmailSender : IdP.Infrastructure.Email.IEmailSender
{
    private readonly System.Threading.Channels.Channel<string> _sent = System.Threading.Channels.Channel.CreateUnbounded<string>();

    public int Count => _sent.Reader.Count;

    public Task SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken cancellationToken = default)
        => _sent.Writer.WriteAsync(textBody, cancellationToken).AsTask();

    public async Task<string> NextAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        return await _sent.Reader.ReadAsync(timeout.Token);
    }
}
