// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// Builds and sends the e-mails with links back to this server. The links give access to the account, so they start with
/// the issuer, when it is configured, and not with the host of the request, which the caller writes.
/// </summary>
public sealed class AccountEmails(UserManager<IdPUser> users, IEmailSender sender, EmailQueue queue, EmailTemplates templates, IIssuerNameService issuer, IReplayCache recent, TimeProvider time)
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    /// <summary>Whether the user can ask for another e-mail: one a minute, so nobody fills a mailbox with them.</summary>
    public Task<bool> TryBeginAsync(IdPUser user, CancellationToken cancellationToken)
        => recent.TryAddAsync("IdP.Email", user.Id, time.GetUtcNow() + Interval, cancellationToken);

    public async Task SendVerificationAsync(HttpContext http, IdPUser user, string? returnUrl = null)
    {
        if (string.IsNullOrEmpty(user.Email))
        {
            return;
        }

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var link = await LinkAsync("/verify-email", ("userId", user.Id), ("token", token), ("returnUrl", returnUrl));
        var (subject, html, text) = templates.VerifyEmail(user.DisplayName, link);
        await sender.SendAsync(user.Email, subject, html, text, http.RequestAborted);
    }

    public async Task SendEmailChangeAsync(HttpContext http, IdPUser user, string newEmail)
    {
        var token = await users.GenerateChangeEmailTokenAsync(user, newEmail);
        var link = await LinkAsync("/verify-email", ("userId", user.Id), ("token", token), ("email", newEmail));
        var (subject, html, text) = templates.VerifyEmail(user.DisplayName, link);
        await sender.SendAsync(newEmail, subject, html, text, http.RequestAborted);
    }

    public async Task SendPasswordResetAsync(HttpContext http, IdPUser user, bool invitation = false)
    {
        if (string.IsNullOrEmpty(user.Email))
        {
            return;
        }

        var link = await ResetLinkAsync(user);
        var (subject, html, text) = invitation ? templates.Invitation(user.DisplayName, link) : templates.ResetPassword(user.DisplayName, link);
        await sender.SendAsync(user.Email, subject, html, text, http.RequestAborted);
    }

    /// <summary>The same, after the answer.</summary>
    public async Task QueuePasswordResetAsync(IdPUser user)
    {
        var (subject, html, text) = templates.ResetPassword(user.DisplayName, await ResetLinkAsync(user));
        queue.Add(user.Email!, subject, html, text);
    }

    private async Task<string> ResetLinkAsync(IdPUser user)
        => await LinkAsync("/reset-password", ("userId", user.Id), ("token", await users.GeneratePasswordResetTokenAsync(user)));

    private async Task<string> LinkAsync(string path, params (string Name, string? Value)[] query)
    {
        var builder = new QueryString();
        foreach (var (name, value) in query.Where(q => q.Value != null))
        {
            builder = builder.Add(name, value!);
        }

        return (await issuer.GetCurrentAsync()).TrimEnd('/') + path + builder.ToUriComponent();
    }
}
