// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure.Email;

/// <summary>Sends e-mails through the SMTP server of <c>IdP:Email:Smtp</c>.</summary>
public sealed class SmtpEmailSender(IOptions<IdPOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken cancellationToken = default)
    {
        var email = options.Value.Email;
        var smtp = email.Smtp;

        using var client = new SmtpClient(smtp.Host, smtp.Port)
        {
            EnableSsl = true,
            Credentials = string.IsNullOrEmpty(smtp.UserName) ? null : new NetworkCredential(smtp.UserName, smtp.Password)
        };

        using var message = new MailMessage
        {
            From = new MailAddress(email.From, email.FromName ?? options.Value.Name),
            Subject = subject,
            Body = textBody,
            IsBodyHtml = false
        };
        message.To.Add(to);
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(htmlBody, null, "text/html"));

        await client.SendMailAsync(message, cancellationToken);
        logger.LogInformation("E-mail \"{Subject}\" sent to {To}", subject, to);
    }
}
