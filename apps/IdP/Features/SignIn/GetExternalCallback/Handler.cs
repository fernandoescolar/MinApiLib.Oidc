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
            return Results.Redirect(PageRoutes.LoginWithError("The external sign-in failed."));
        }

        var scheme = properties.Items["scheme"]!;
        var returnUrl = properties.Items["returnUrl"];
        var link = properties.Items["mode"] == "link";
        var providerKey = external.FindFirst(JwtClaimTypes.Subject)?.Value ?? external.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var provider = await request.Db.IdentityProviders.Find(p => p.Alias == scheme).FirstOrDefaultAsync(cancellationToken);

        await http.SignOutAsync(OidcServerConstants.ExternalCookieAuthenticationScheme);

        if (providerKey == null || provider == null)
        {
            return Results.Redirect(PageRoutes.LoginWithError("The external provider did not identify the user."));
        }

        var existing = await request.Users.FindByLoginAsync(scheme, providerKey);
        var login = new UserLoginInfo(scheme, providerKey, provider.DisplayName);
        return link
            ? await LinkAsync(request, login, existing, properties.Items["linkTo"], returnUrl)
            : await SignInAsync(request, provider, login, existing, external, returnUrl);
    }

    // From the linked accounts page: the external account is added to the signed-in user.
    private static async Task<IResult> LinkAsync(Request request, UserLoginInfo login, IdPUser? existing, string? linkTo, string? returnUrl)
    {
        var current = await request.Users.FindByIdAsync(linkTo ?? string.Empty);
        if (current == null)
        {
            return FlowPages.RedirectToLogin(returnUrl);
        }

        if (existing != null && existing.Id != current.Id)
        {
            return Results.Redirect(PageRoutes.AccountLinked + "?error=" + Uri.EscapeDataString($"That {login.ProviderDisplayName} account is linked to another user."));
        }

        await request.Users.AddLoginAsync(current, login);
        await request.Events.RaiseAsync(new AuditEvent("External account linked", current.Id, current.UserName, current.Id, $"{login.ProviderDisplayName} linked"));
        return Results.Redirect(SignIn.IsLocal(returnUrl) ? returnUrl! : PageRoutes.AccountLinked);
    }

    // From the login page: the user linked to the external account signs in. Without one, the account with the same
    // e-mail is linked when the provider is trusted, or a new account is created when the provider provisions them.
    private static async Task<IResult> SignInAsync(Request request, IdentityProviderDocument provider, UserLoginInfo login, IdPUser? existing, ClaimsPrincipal external, string? returnUrl)
    {
        var (scheme, providerKey, displayName) = (login.LoginProvider, login.ProviderKey, provider.DisplayName);
        var email = external.FindFirst(JwtClaimTypes.Email)?.Value ?? external.FindFirst(ClaimTypes.Email)?.Value;
        var user = existing;
        if (user == null && provider.TrustEmail && email != null)
        {
            user = await request.Users.FindByEmailAsync(email);
            if (user != null)
            {
                await request.Users.AddLoginAsync(user, login);
            }
        }

        if (user == null)
        {
            if (!provider.AutoProvision)
            {
                await request.Events.RaiseAsync(new UserLoginFailureEvent($"{scheme}:{providerKey}", "no linked account"));
                return Results.Redirect(PageRoutes.LoginWithError($"No account is linked to that {displayName} identity. Sign in and link it from your account."));
            }

            var emailVerified = provider.TrustEmail
                || string.Equals(external.FindFirst(JwtClaimTypes.EmailVerified)?.Value, "true", StringComparison.OrdinalIgnoreCase);
            user = await ProvisionAsync(request.Users, scheme, providerKey, displayName, email, emailVerified, external);
            if (user == null)
            {
                return Results.Redirect(PageRoutes.LoginWithError("The account could not be created."));
            }

            await request.Events.RaiseAsync(new AuditEvent("User provisioned", user.Id, user.UserName, scheme, $"Created from {displayName}"));
        }

        if (!user.Enabled || await request.Users.IsLockedOutAsync(user))
        {
            return Results.Redirect(PageRoutes.LoginWithError("This account cannot sign in right now."));
        }

        await SignIn.WithExternalProviderAsync(request.HttpContext, user, scheme, request.Db, request.Events);
        var context = returnUrl == null ? null : await request.Interaction.GetAuthorizationContextAsync(returnUrl);
        return SignIn.Return(returnUrl, context);
    }

    private static async Task<IdPUser?> ProvisionAsync(UserManager<IdPUser> users, string scheme, string providerKey, string displayName, string? email, bool emailVerified, ClaimsPrincipal external)
    {
        var preferred = external.FindFirst(JwtClaimTypes.PreferredUserName)?.Value ?? email ?? $"{scheme}_{providerKey}";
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
