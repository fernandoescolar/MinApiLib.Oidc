// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure.Email;

/// <summary>Writes the e-mails to the log instead of sending them: for development, and when no SMTP server is configured.</summary>
public sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken cancellationToken = default)
    {
        logger.LogWarning("No SMTP server is configured (IdP:Email:Smtp:Host). E-mail to {To}: {Subject}\n{Body}", to, subject, textBody);
        return Task.CompletedTask;
    }
}
