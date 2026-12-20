// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetExternalCallback;

/// <summary>
/// The external provider has authenticated the user. Finds the local account linked to the external identity, or
/// creates one (when the provider allows it), signs the user in and returns to the authorize request.
/// </summary>
public sealed record Handler() : GetHandlerAsync<Request>("/external/callback")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetExternalCallback")
            .WithTags("SignIn");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        var result = await http.AuthenticateAsync(OidcServerConstants.ExternalCookieAuthenticationScheme);
        if (result is not { Succeeded: true, Principal: var external, Properties: var properties })
        {
            return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.ExternalFailed));
        }

        var scheme = properties.Items["scheme"]!;
        var returnUrl = properties.Items["returnUrl"];
        var link = properties.Items["mode"] == "link";
        var providerKey = external.FindFirst(JwtClaimTypes.Subject)?.Value ?? external.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var provider = await request.Db.IdentityProviders.FindAsync(p => p.Alias == scheme && p.Enabled, cancellationToken);

        await http.SignOutAsync(OidcServerConstants.ExternalCookieAuthenticationScheme);

        if (providerKey == null || provider == null)
        {
            return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.ExternalUnidentified));
        }

        var existing = await request.Users.FindByLoginAsync(scheme, providerKey);
        var login = new UserLoginInfo(scheme, providerKey, provider.DisplayName);
        return link
            ? await LinkAsync(request, login, existing, properties.Items["linkTo"], returnUrl)
            : await SignInAsync(request, provider, login, existing, external, returnUrl);
    }

    // From the linked accounts page: the external account is added to the signed-in user, if it is still who asked.
    private static async Task<IResult> LinkAsync(Request request, UserLoginInfo login, IdPUser? existing, string? linkTo, string? returnUrl)
    {
        var session = request.HttpContext.User;
        var current = session.Identity?.IsAuthenticated == true && session.GetSubjectId() == linkTo ? await request.Users.FindByIdAsync(linkTo) : null;
        if (current == null)
        {
            return FlowPages.RedirectToLogin(returnUrl);
        }

        if (existing != null && existing.Id != current.Id)
        {
            return Results.Redirect(PageRoutes.AccountLinked + "?error=taken");
        }

        await request.Users.AddLoginAsync(current, login);
        await request.Events.RaiseAsync(new AuditEvent("External account linked", current.Id, current.UserName, current.Id, $"{login.ProviderDisplayName} linked"));
        return Results.Redirect(SignIn.IsLocal(returnUrl) ? returnUrl! : PageRoutes.AccountLinked);
    }

    // From the login page: the user linked to the external account signs in. Without one, the account with the same
    // e-mail is linked when the provider is trusted, or a new account is created when the provider provisions them.
    // The address links only when both sides proved it: otherwise who registered it first here, or wrote it there, would
    // share the account with its owner.
    private static async Task<IResult> SignInAsync(Request request, IdentityProviderDocument provider, UserLoginInfo login, IdPUser? existing, ClaimsPrincipal external, string? returnUrl)
    {
        var (scheme, providerKey, displayName) = (login.LoginProvider, login.ProviderKey, provider.DisplayName);
        var email = external.FindFirst(JwtClaimTypes.Email)?.Value ?? external.FindFirst(ClaimTypes.Email)?.Value;
        var emailVerified = provider.TrustEmail && !string.Equals(external.FindFirst(JwtClaimTypes.EmailVerified)?.Value, "false", StringComparison.OrdinalIgnoreCase);
        var user = existing;
        if (user == null && email != null && await request.Users.FindByEmailAsync(email) is { } owner)
        {
            if (!emailVerified || !owner.EmailConfirmed)
            {
                await request.Events.RaiseAsync(new UserLoginFailureEvent($"{scheme}:{providerKey}", "the e-mail is of another account"));
                return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.ExternalNotLinked));
            }

            user = owner;
            await request.Users.AddLoginAsync(user, login);
        }

        if (user == null)
        {
            if (!provider.AutoProvision)
            {
                await request.Events.RaiseAsync(new UserLoginFailureEvent($"{scheme}:{providerKey}", "no linked account"));
                return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.ExternalNotLinked));
            }

            user = await ProvisionAsync(request.Users, scheme, providerKey, displayName, email, emailVerified, external);
            if (user == null)
            {
                return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.ExternalNotCreated));
            }

            await request.Events.RaiseAsync(new AuditEvent("User provisioned", user.Id, user.UserName, scheme, $"Created from {displayName}"));
        }

        if (!user.Enabled || await request.Users.IsLockedOutAsync(user))
        {
            return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.CannotSignIn));
        }

        if (user.TwoFactorEnabled)
        {
            request.Mfa.Save(request.HttpContext, user, scheme, returnUrl);
            return Results.Redirect(PageRoutes.LoginMfa);
        }

        await SignIn.WithExternalProviderAsync(request.HttpContext, user, scheme, request.Db, request.Events);
        var context = returnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(returnUrl);
        return SignIn.Return(returnUrl, context);
    }

    private static async Task<IdPUser?> ProvisionAsync(UserManager<IdPUser> users, string scheme, string providerKey, string displayName, string? email, bool emailVerified, ClaimsPrincipal external)
    {
        var preferred = external.FindFirst(JwtClaimTypes.PreferredUserName)?.Value ?? email ?? $"{scheme}_{providerKey}";
        if (preferred.Contains('@') && !string.Equals(preferred, email, StringComparison.OrdinalIgnoreCase))
        {
            // It may be the address of another, who would find this account when it signs in with it.
            preferred = preferred[..preferred.IndexOf('@', StringComparison.Ordinal)];
        }

        var userName = new string(preferred.Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or '_' or '@' or '+').ToArray());
        if (userName.Length == 0)
        {
            userName = $"{scheme}_{Guid.NewGuid():N}";
        }

        if (await users.FindByNameAsync(userName) != null)
        {
            userName = $"{userName}_{Guid.NewGuid().ToString("N")[..6]}";
        }

        var user = new IdPUser
        {
            UserName = userName,
            Email = email,
            EmailConfirmed = email != null && emailVerified,
            FirstName = external.FindFirst(JwtClaimTypes.GivenName)?.Value ?? external.FindFirst(ClaimTypes.GivenName)?.Value,
            LastName = external.FindFirst(JwtClaimTypes.FamilyName)?.Value ?? external.FindFirst(ClaimTypes.Surname)?.Value
        };

        if (user.FirstName == null && user.LastName == null && external.FindFirst(JwtClaimTypes.Name)?.Value is { } name)
        {
            user.FirstName = name;
        }

        if (external.FindFirst(JwtClaimTypes.Picture)?.Value is { } picture)
        {
            user.Attributes[JwtClaimTypes.Picture] = picture;
        }

        if (external.FindFirst(JwtClaimTypes.Locale)?.Value is { } locale)
        {
            user.Attributes[JwtClaimTypes.Locale] = locale;
        }

        var result = await users.CreateAsync(user);
        if (!result.Succeeded)
        {
            return null;
        }

        await users.AddLoginAsync(user, new UserLoginInfo(scheme, providerKey, displayName));
        return user;
    }
}
