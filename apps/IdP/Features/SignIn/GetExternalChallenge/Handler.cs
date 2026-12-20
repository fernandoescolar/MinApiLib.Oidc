// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetExternalChallenge;

/// <summary>
/// Starts a sign-in with an external provider: a challenge to its scheme, which comes back to <see cref="ExternalCallback"/>
/// through the external cookie. With <c>mode=link</c>, the signed-in user links the external account to theirs instead,
/// when the link came from its own page: see <see cref="ExternalLink"/>.
/// </summary>
public sealed record Handler() : GetHandlerAsync<Request>("/external/challenge")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetExternalChallenge")
            .WithTags("SignIn");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Scheme == null || await request.Schemes.GetSchemeAsync(request.Scheme) == null)
        {
            return Results.Redirect(PageRoutes.LoginWithError(LoginErrors.UnknownProvider));
        }

        var returnUrl = request.ReturnUrl != null && (request.Interaction.IsValidReturnUrl(request.ReturnUrl) || SignIn.IsLocal(request.ReturnUrl)) ? request.ReturnUrl : PageRoutes.Account;
        var link = request.Mode == "link" && request.HttpContext.User.Identity?.IsAuthenticated == true;
        if (link && !request.Links.IsValid(request.Token, request.HttpContext.User.GetSubjectId(), request.Scheme))
        {
            return Results.Redirect(PageRoutes.AccountLinked + "?error=expired");
        }

        if (link && !ApiAuth.IsRecent(request.HttpContext))
        {
            return Results.Redirect(PageRoutes.LoginAgain(PageRoutes.AccountLinked));
        }

        var properties = new AuthenticationProperties
        {
            RedirectUri = "/external/callback",
            Items =
            {
                ["scheme"] = request.Scheme,
                ["returnUrl"] = returnUrl,
                ["mode"] = link ? "link" : "signin",
                ["linkTo"] = link ? request.HttpContext.User.GetSubjectId() : string.Empty
            }
        };

        return Results.Challenge(properties, [request.Scheme]);
    }
}
