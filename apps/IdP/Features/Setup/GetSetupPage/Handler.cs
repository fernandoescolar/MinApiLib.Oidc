// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSetupPage;

/// <summary>The page that creates the first administrator. It does not exist once there is one.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.Setup)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetSetupPage")
            .WithTags("Setup");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await request.Setup.IsPendingAsync(cancellationToken))
        {
            return Results.NotFound();
        }

        // Another code, if the one in the log has expired.
        await request.Setup.AnnounceAsync(cancellationToken);
        var admin = request.Pages.Options.Admin;
        return SetupView.Render(request.Pages, request.HttpContext, null, admin.UserName, admin.Email);
    }
}
