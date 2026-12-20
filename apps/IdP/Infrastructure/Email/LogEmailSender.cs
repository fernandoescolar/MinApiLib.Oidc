// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure.Email;

/// <summary>
/// Stands in when no SMTP server is configured. In development it writes the e-mails to the log. Elsewhere it only says
/// that there was one: whoever reads the log could follow the links, and choose the password of anybody.
/// </summary>
public sealed class LogEmailSender(ILogger<LogEmailSender> logger, IOptions<IdPOptions> options, IWebHostEnvironment environment) : IEmailSender
{
    public Task SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken cancellationToken = default)
    {
        if (options.Value.Email.LogContents ?? environment.IsDevelopment())
        {
            logger.LogWarning("No SMTP server is configured (IdP:Email:Smtp:Host). E-mail to {To}: {Subject}\n{Body}", to, subject, textBody);
        }
        else
        {
            logger.LogWarning("No SMTP server is configured (IdP:Email:Smtp:Host): an e-mail was not sent: {Subject}", subject);
        }

        return Task.CompletedTask;
    }
}
