// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetHomePage;

/// <summary>The root: the account console, or the login page.</summary>
public sealed record Handler() : GetHandler<Request>("/")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetHomePage")
            .WithTags("Site");

    protected override IResult Handle(Request request) => Results.Redirect(PageRoutes.Account);
}
