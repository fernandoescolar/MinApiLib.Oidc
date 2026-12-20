// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostLogoutForm;

public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.Logout)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostLogoutForm")
            .WithTags("SignIn");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
        => Logout.SignOutAsync(request.HttpContext, request.LogoutId, request.Interaction, request.Events, request.Pages, request.Saml);
}
