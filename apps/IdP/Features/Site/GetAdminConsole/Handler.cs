// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetAdminConsole;

/// <summary>The administration console (<c>/admin/...</c>), for users with the <c>admin</c> role.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/admin/{**path}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetAdminConsole")
            .WithTags("Site");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true)
        {
            return FlowPages.RedirectToLogin(http.Request.Path + http.Request.QueryString);
        }

        if (!await request.Access.IsAdminAsync(http.User, cancellationToken))
        {
            return request.Pages.Message("Administrators only",
                "Your account does not have the admin role, which the administration console needs.", PageRoutes.Account, "Go to my account", error: true);
        }

        return request.Spa.Render("admin", "Administration", await ConsoleModel.ForAsync(http, request.Antiforgery, request.Options.Value, request.Issuer));
    }
}
