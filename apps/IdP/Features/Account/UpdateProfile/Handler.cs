// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateProfile;

/// <summary>Saves the user's own profile. A new e-mail is not saved: a link to confirm it is sent there.</summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/account/profile")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces<Response>()
            .ProducesValidationProblem()
            .WithName("UpdateProfile")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        var body = request.Body;
        if (user.Directory != null && (Changes(body.FirstName, user.FirstName) || Changes(body.LastName, user.LastName) || Changes(body.PhoneNumber, user.PhoneNumber) || Changes(body.Email, user.Email)))
        {
            return ApiErrors.Validation("Your name, e-mail and phone number come from your organization: change them there.");
        }

        user.FirstName = body.FirstName?.Trim();
        user.LastName = body.LastName?.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(body.PhoneNumber) ? null : body.PhoneNumber.Trim();
        if (body.Attributes != null)
        {
            // The applications trust the attributes: the user writes only the ones about its profile.
            var editable = ProfileAttributes.EditableBy(request.Options.Value);
            foreach (var (key, value) in body.Attributes.Where(a => editable.Contains(a.Key, StringComparer.Ordinal)))
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    user.Attributes.Remove(key);
                }
                else
                {
                    user.Attributes[key] = value.Trim();
                }
            }
        }

        // The e-mail is checked before anything is saved, so a 400 means nothing changed.
        var newEmail = body.Email?.Trim();
        var emailChangePending = !string.IsNullOrEmpty(newEmail) && !string.Equals(newEmail, user.Email, StringComparison.OrdinalIgnoreCase);
        if (emailChangePending && await request.Users.FindByEmailAsync(newEmail!) != null)
        {
            return ApiErrors.Validation("Another account uses that e-mail.", "email");
        }

        if (emailChangePending && !ApiAuth.IsRecent(request.HttpContext))
        {
            return ApiErrors.RecentSignInRequired();
        }

        if (emailChangePending && !await request.Emails.TryBeginAsync(user, cancellationToken))
        {
            return ApiErrors.Validation("We sent you an e-mail a moment ago. Wait a minute before asking for another.", "email");
        }

        var result = await request.Users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return ApiErrors.Identity(result);
        }

        if (emailChangePending)
        {
            await request.Emails.SendEmailChangeAsync(request.HttpContext, user, newEmail!);
        }

        await request.Events.RaiseAsync(new AuditEvent("Profile updated", user.Id, user.UserName, user.Id, "By the user"));
        return Results.Ok(new Response(await ResponseProfile.FromAsync(user, request.Db, request.Users, ProfileAttributes.EditableBy(request.Options.Value), cancellationToken), emailChangePending, emailChangePending ? newEmail : null));
    }

    private static bool Changes(string? value, string? current) => (value?.Trim() ?? string.Empty) != (current ?? string.Empty);
}
