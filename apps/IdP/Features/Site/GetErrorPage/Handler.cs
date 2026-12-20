// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetErrorPage;

/// <summary>Shows protocol errors that cannot be sent back to the client, such as an unknown redirect URI.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.Error)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetErrorPage")
            .WithTags("Site");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var error = request.ErrorId == null ? null : await request.Interaction.GetErrorContextAsync(request.ErrorId);

        return request.Pages.Render("error", "Error", new
        {
            error = error?.Error,
            errorDescription = error?.ErrorDescription,
            requestId = error?.RequestId
        });
    }
}
