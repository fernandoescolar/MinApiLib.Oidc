// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure.Email;

/// <summary>
/// Sends e-mails after the answer, for the pages that must not tell whether there was one to send: waiting for the SMTP
/// server would.
/// </summary>
public sealed class EmailQueue(IEmailSender sender, ILogger<EmailQueue> logger) : BackgroundService
{
    private readonly Channel<(string To, string Subject, string Html, string Text)> _emails
        = Channel.CreateBounded<(string, string, string, string)>(new BoundedChannelOptions(1000) { SingleReader = true, FullMode = BoundedChannelFullMode.DropWrite });

    public void Add(string to, string subject, string htmlBody, string textBody) => _emails.Writer.TryWrite((to, subject, htmlBody, textBody));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var (to, subject, html, text) in _emails.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await sender.SendAsync(to, subject, html, text, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "An e-mail could not be sent: {Subject}", subject);
            }
        }
    }
}
