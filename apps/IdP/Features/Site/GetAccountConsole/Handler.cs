// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetAccountConsole;

/// <summary>
/// The account console (<c>/account/...</c>): a single-page application for the signed-in user. Its routes are
/// client-side, so every path renders the same page.
/// </summary>
public sealed record Handler() : GetHandlerAsync<Request>("/account/{**path}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetAccountConsole")
            .WithTags("Site");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true)
        {
            return FlowPages.RedirectToLogin(http.Request.Path + http.Request.QueryString);
        }

        return request.Spa.Render("account", "My account", await ConsoleModel.ForAsync(http, request.Antiforgery, request.Options.Value, request.Issuer));
    }
}
