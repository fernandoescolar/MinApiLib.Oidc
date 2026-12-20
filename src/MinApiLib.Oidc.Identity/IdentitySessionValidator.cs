// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// Ties the server's session cookie to the user of ASP.NET Core Identity: a session ends when the user is gone, is not
/// active, or has a new security stamp (a new password, authenticator, e-mail address or external login).
/// </summary>
/// <typeparam name="TUser">The user type.</typeparam>
public class IdentitySessionValidator<TUser>
    where TUser : class
{
    private const string ValidatedAtItem = ".minapilib.identity.validated";

    private readonly IdentityProfileService<TUser> _profile;
    private readonly OidcIdentityOptions _options;
    private readonly TimeProvider _clock;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="IdentitySessionValidator{TUser}"/> class.
    /// </summary>
    public IdentitySessionValidator(
        UserManager<TUser> users,
        IdentityProfileService<TUser> profile,
        OidcIdentityOptions options,
        TimeProvider clock,
        ILogger<IdentitySessionValidator<TUser>> logger)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);
        Users = users;
        _profile = profile;
        _options = options;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>
    /// The user manager.
    /// </summary>
    protected UserManager<TUser> Users { get; }

    /// <summary>
    /// Checks the session cookie; registered as its <c>OnValidatePrincipal</c> event.
    /// </summary>
    /// <remarks>
    /// A session without the stamp claim, from before the claim was issued, is only checked for the user being active.
    /// A rejected cookie is deleted here, because signing out would authenticate again through this same check.
    /// </remarks>
    public virtual async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var subject = context.Principal?.FindFirst(JwtClaimTypes.Subject)?.Value;
        if (subject == null || !IsDue(context.Properties))
        {
            return;
        }

        var stamp = context.Principal!.FindFirst(OidcIdentityConstants.SecurityStampClaimType)?.Value;
        if (await IsValidAsync(subject, stamp).ConfigureAwait(false))
        {
            if (_options.SecurityStampValidationInterval > TimeSpan.Zero)
            {
                context.Properties.Items[ValidatedAtItem] = _clock.GetUtcNow().ToString("o", CultureInfo.InvariantCulture);
                context.ShouldRenew = true;
            }

            return;
        }

        _logger.SessionRejected(subject);
        context.RejectPrincipal();
        context.Options.CookieManager.DeleteCookie(context.HttpContext, context.Options.Cookie.Name!, context.Options.Cookie.Build(context.HttpContext));
    }

    /// <summary>
    /// Re-issues the current session cookie with the user's current security stamp, so the user who just changed a
    /// credential stays signed in. Does nothing when the request set
    /// <see cref="OidcIdentityConstants.SkipSessionRefreshItem"/>, the user is not signed in, or the stamp is the same.
    /// </summary>
    public virtual async Task RefreshAsync(HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);

        if (http.Items.ContainsKey(OidcIdentityConstants.SkipSessionRefreshItem) || http.User.Identity is not ClaimsIdentity { IsAuthenticated: true } identity)
        {
            return;
        }

        var subject = identity.FindFirst(JwtClaimTypes.Subject)?.Value;
        var stamp = identity.FindFirst(OidcIdentityConstants.SecurityStampClaimType)?.Value;
        if (subject == null || stamp == null || !Users.SupportsUserSecurityStamp)
        {
            return;
        }

        var user = await Users.FindByIdAsync(subject).ConfigureAwait(false);
        if (user == null || !await _profile.IsUserActiveAsync(user).ConfigureAwait(false))
        {
            return;
        }

        var current = await Users.GetSecurityStampAsync(user).ConfigureAwait(false);
        if (string.Equals(stamp, current, StringComparison.Ordinal))
        {
            return;
        }

        var claims = identity.Claims.Where(c => c.Type != OidcIdentityConstants.SecurityStampClaimType)
            .Append(new Claim(OidcIdentityConstants.SecurityStampClaimType, current))
            .ToList();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, identity.AuthenticationType, identity.NameClaimType, identity.RoleClaimType));
        var authentication = await http.AuthenticateAsync().ConfigureAwait(false);
        await http.SignInAsync(principal, authentication.Properties).ConfigureAwait(false);
    }

    /// <summary>
    /// Whether the session of <paramref name="subject"/>, started with <paramref name="stamp"/>, is still valid.
    /// </summary>
    protected virtual async Task<bool> IsValidAsync(string subject, string? stamp)
    {
        var user = await Users.FindByIdAsync(subject).ConfigureAwait(false);
        if (user == null || !await _profile.IsUserActiveAsync(user).ConfigureAwait(false))
        {
            return false;
        }

        return stamp == null
            || !Users.SupportsUserSecurityStamp
            || string.Equals(stamp, await Users.GetSecurityStampAsync(user).ConfigureAwait(false), StringComparison.Ordinal);
    }

    private bool IsDue(AuthenticationProperties properties)
    {
        if (_options.SecurityStampValidationInterval <= TimeSpan.Zero
            || !properties.Items.TryGetValue(ValidatedAtItem, out var value)
            || !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var validatedAt))
        {
            return true;
        }

        return _clock.GetUtcNow() - validatedAt >= _options.SecurityStampValidationInterval;
    }
}
