// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Sessions;

internal class OidcServerAuthenticationService : IAuthenticationService
{
    private readonly IAuthenticationService _inner;
    private readonly IAuthenticationSchemeProvider _schemes;
    private readonly TimeProvider _clock;
    private readonly IUserSession _session;
    private readonly IEventService _events;
    private readonly ILogger<OidcServerAuthenticationService> _logger;

    public OidcServerAuthenticationService(
        [FromKeyedServices(DecoratorServiceCollectionExtensions.InnerServiceKey)] IAuthenticationService inner,
        IAuthenticationSchemeProvider schemes,
        TimeProvider clock,
        IUserSession session,
        IEventService events,
        ILogger<OidcServerAuthenticationService> logger)
    {
        _inner = inner;

        _schemes = schemes;
        _clock = clock;
        _session = session;
        _events = events;
        _logger = logger;
    }

    public async Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
    {
        var defaultScheme = await _schemes.GetDefaultSignInSchemeAsync();
        var cookieScheme = await context.GetCookieAuthenticationSchemeAsync();

        if ((scheme == null && defaultScheme?.Name == cookieScheme) || scheme == cookieScheme)
        {
            AugmentPrincipal(principal);

            properties ??= new AuthenticationProperties();
            await _session.CreateSessionIdAsync(principal, properties);
        }

        await _inner.SignInAsync(context, scheme, principal, properties);
    }

    private void AugmentPrincipal(ClaimsPrincipal principal)
    {
        _logger.AugmentingSignInContext();

        AssertRequiredClaims(principal);
        AugmentMissingClaims(principal, _clock.GetUtcNow().UtcDateTime);
    }

    public async Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        var defaultScheme = await _schemes.GetDefaultSignOutSchemeAsync();
        var cookieScheme = await context.GetCookieAuthenticationSchemeAsync();

        // Only the first sign-out of the cookie scheme in a request ends the session: a host may sign out of
        // several schemes, or call SignOutAsync twice.
        var endsSession = ((scheme == null && defaultScheme?.Name == cookieScheme) || scheme == cookieScheme)
            && !context.GetSignOutCalled();

        ClaimsPrincipal? user = null;
        LogoutNotificationContext? logoutContext = null;
        if (endsSession)
        {
            context.SetSignOutCalled();

            // Read the session before the cookie handler drops it.
            user = await _session.GetUserAsync();
            logoutContext = await _session.GetLogoutNotificationContext();
        }

        await _inner.SignOutAsync(context, scheme, properties);

        if (!endsSession)
        {
            return;
        }

        _logger.ProcessingPostSignOutCleanup();
        await _session.RemoveSessionIdCookieAsync();

        if (logoutContext != null)
        {
            await SendBackChannelLogoutNotificationsAsync(context, logoutContext);
        }

        if (user != null)
        {
            await _events.RaiseAsync(new UserLogoutSuccessEvent(user.GetSubjectId(), user.GetDisplayName()));
        }
    }

    private async Task SendBackChannelLogoutNotificationsAsync(HttpContext context, LogoutNotificationContext logoutContext)
    {
        var options = context.RequestServices.GetRequiredService<OidcServerOptions>();
        if (options.Authentication.SendBackChannelLogoutNotificationsInBackground)
        {
            var queue = context.RequestServices.GetService<BackChannelLogoutQueue>();
            if (queue != null && queue.TryEnqueue(BackChannelLogoutWorkItem.Create(context, logoutContext)))
            {
                _logger.BackChannelLogoutQueued(logoutContext.SessionId);
                return;
            }
        }

        await context.RequestServices.GetRequiredService<IBackChannelLogoutService>().SendLogoutNotificationsAsync(logoutContext);
    }

    public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
    {
        return _inner.AuthenticateAsync(context, scheme);
    }

    public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        return _inner.ChallengeAsync(context, scheme, properties);
    }

    public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        return _inner.ForbidAsync(context, scheme, properties);
    }

    private void AssertRequiredClaims(ClaimsPrincipal principal)
    {
        if (principal.Identities.Count() != 1) throw new InvalidOperationException("only a single identity supported");
        if (principal.FindFirst(JwtClaimTypes.Subject) == null) throw new InvalidOperationException("sub claim is missing");
    }

    private void AugmentMissingClaims(ClaimsPrincipal principal, DateTime authTime)
    {
        var identity = principal.Identities.First();

        var amr = identity.FindFirst(ClaimTypes.AuthenticationMethod);
        if (amr != null &&
            identity.FindFirst(JwtClaimTypes.IdentityProvider) == null &&
            identity.FindFirst(JwtClaimTypes.AuthenticationMethod) == null)
        {
            _logger.RemovingAmrClaim(amr.Value);
            identity.RemoveClaim(amr);

            _logger.AddingIdpClaim(amr.Value);
            identity.AddClaim(new Claim(JwtClaimTypes.IdentityProvider, amr.Value));

            _logger.AddingAmrClaim(Constants.ExternalAuthenticationMethod);
            identity.AddClaim(new Claim(JwtClaimTypes.AuthenticationMethod, Constants.ExternalAuthenticationMethod));
        }

        if (identity.FindFirst(JwtClaimTypes.IdentityProvider) == null)
        {
            _logger.AddingIdpClaim(OidcServerConstants.LocalIdentityProvider);
            identity.AddClaim(new Claim(JwtClaimTypes.IdentityProvider, OidcServerConstants.LocalIdentityProvider));
        }

        if (identity.FindFirst(JwtClaimTypes.AuthenticationMethod) == null)
        {
            if (identity.FindFirst(JwtClaimTypes.IdentityProvider)!.Value == OidcServerConstants.LocalIdentityProvider)
            {
                _logger.AddingAmrClaim(OidcConstants.AuthenticationMethods.Password);
                identity.AddClaim(new Claim(JwtClaimTypes.AuthenticationMethod, OidcConstants.AuthenticationMethods.Password));
            }
            else
            {
                _logger.AddingAmrClaim(Constants.ExternalAuthenticationMethod);
                identity.AddClaim(new Claim(JwtClaimTypes.AuthenticationMethod, Constants.ExternalAuthenticationMethod));
            }
        }

        if (identity.FindFirst(JwtClaimTypes.AuthenticationTime) == null)
        {
            var time = new DateTimeOffset(authTime).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

            _logger.AddingAuthTimeClaim(time);
            identity.AddClaim(new Claim(JwtClaimTypes.AuthenticationTime, time, ClaimValueTypes.Integer64));
        }
    }
}
