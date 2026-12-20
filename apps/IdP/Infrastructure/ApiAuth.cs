// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>
/// Authentication of the JSON APIs. A request with an <c>Authorization</c> header carries an access token of this
/// server with the <c>OidcServerApi</c> scope (the local API scheme); any other request uses the session cookie and,
/// when it changes something, must carry the antiforgery token in the <see cref="AntiforgeryModel.Header"/>
/// header. The administration API also needs the <c>admin</c> role, which is checked in the database: see
/// <see cref="AdminAccess"/>.
/// </summary>
public static class ApiAuth
{
    public const string AdminRole = "admin";

    /// <summary>Call it first in <c>Configure</c>: the filters run in order, and this one must answer before validation.</summary>
    public static RouteHandlerBuilder RequireUser(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter(Filter(requireAdmin: false))
            .ProducesProblem(StatusCodes.Status401Unauthorized);

    /// <inheritdoc cref="RequireUser"/>
    public static RouteHandlerBuilder RequireAdmin(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter(Filter(requireAdmin: true))
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    /// <summary>
    /// Call it after <see cref="RequireUser"/> in what changes how the user signs in: with a session that was left open or
    /// stolen, nobody should be able to keep the account.
    /// </summary>
    public static RouteHandlerBuilder RequireRecentSignIn(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter(async (context, next) => IsRecent(context.HttpContext) ? await next(context) : ApiErrors.RecentSignInRequired())
            .ProducesProblem(StatusCodes.Status403Forbidden);

    /// <summary>Whether the user signed in a short time ago.</summary>
    public static bool IsRecent(HttpContext http)
    {
        var services = http.RequestServices;
        return long.TryParse(http.User.FindFirst(JwtClaimTypes.AuthenticationTime)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var signedIn)
            && services.GetRequiredService<TimeProvider>().GetUtcNow().ToUnixTimeSeconds() - signedIn <= services.GetRequiredService<IOptions<IdPOptions>>().Value.SignIn.RecentMinutes * 60L;
    }

    private static Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>> Filter(bool requireAdmin)
        => async (context, next) =>
        {
            var http = context.HttpContext;
            var result = await AuthenticateAsync(http);
            // The token of a client has no user: these APIs are for people.
            if (result is not { Succeeded: true, Principal: var principal } || string.IsNullOrEmpty(principal.FindFirst(JwtClaimTypes.Subject)?.Value))
            {
                return ApiErrors.Unauthorized();
            }

            if (requireAdmin && !await http.RequestServices.GetRequiredService<AdminAccess>().IsAdminAsync(principal, http.RequestAborted))
            {
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "This API needs the admin role.");
            }

            http.User = principal;
            var response = await next(context);

            // An account operation may have renewed the security stamp: keep this session.
            if (!http.Request.Headers.ContainsKey("Authorization"))
            {
                await http.RefreshIdentitySessionAsync<IdPUser>();
            }

            return response;
        };

    private static async Task<AuthenticateResult> AuthenticateAsync(HttpContext http)
    {
        if (http.Request.Headers.ContainsKey("Authorization"))
        {
            return await http.AuthenticateAsync(OidcServerConstants.LocalApi.AuthenticationScheme);
        }

        var cookie = await http.AuthenticateAsync();
        if (!cookie.Succeeded)
        {
            return cookie;
        }

        if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method) && !HttpMethods.IsOptions(http.Request.Method))
        {
            // Cookie authentication is ambient, so a state-changing request needs the token of the page that made it.
            var antiforgery = http.RequestServices.GetRequiredService<IAntiforgery>();
            try
            {
                await antiforgery.ValidateRequestAsync(http);
            }
            catch (AntiforgeryValidationException)
            {
                return AuthenticateResult.Fail("The antiforgery token is missing or invalid.");
            }
        }

        return cookie;
    }
}
