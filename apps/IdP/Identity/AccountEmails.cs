// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>Builds and sends the e-mails with links back to this server.</summary>
public sealed class AccountEmails(UserManager<IdPUser> users, IEmailSender sender, EmailTemplates templates)
{
    public async Task SendVerificationAsync(HttpContext http, IdPUser user, string? returnUrl = null)
    {
        if (string.IsNullOrEmpty(user.Email))
        {
            return;
        }

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var link = Link(http, "/verify-email", ("userId", user.Id), ("token", token), ("returnUrl", returnUrl));
        var (subject, html, text) = templates.VerifyEmail(user.DisplayName, link);
        await sender.SendAsync(user.Email, subject, html, text, http.RequestAborted);
    }

    public async Task SendEmailChangeAsync(HttpContext http, IdPUser user, string newEmail)
    {
        var token = await users.GenerateChangeEmailTokenAsync(user, newEmail);
        var link = Link(http, "/verify-email", ("userId", user.Id), ("token", token), ("email", newEmail));
        var (subject, html, text) = templates.VerifyEmail(user.DisplayName, link);
        await sender.SendAsync(newEmail, subject, html, text, http.RequestAborted);
    }

    public async Task SendPasswordResetAsync(HttpContext http, IdPUser user, bool invitation = false)
    {
        if (string.IsNullOrEmpty(user.Email))
        {
            return;
        }

        var token = await users.GeneratePasswordResetTokenAsync(user);
        var link = Link(http, "/reset-password", ("userId", user.Id), ("token", token));
        var (subject, html, text) = invitation ? templates.Invitation(user.DisplayName, link) : templates.ResetPassword(user.DisplayName, link);
        await sender.SendAsync(user.Email, subject, html, text, http.RequestAborted);
    }

    private static string Link(HttpContext http, string path, params (string Name, string? Value)[] query)
    {
        var builder = new QueryString();
        foreach (var (name, value) in query.Where(q => q.Value != null))
        {
            builder = builder.Add(name, value!);
        }

        return MinApiLib.Oidc.Server.Core.Extensions.HttpContextExtensions.GetOidcServerBaseUrl(http).TrimEnd('/') + path + builder.ToUriComponent();
    }
}
