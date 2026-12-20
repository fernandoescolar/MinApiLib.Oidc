// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Server.Pages;

public sealed record HomePage() : GetHandler<HomePage.Request>("/")
{
    public readonly record struct Request([FromServices] SpaPages Spa);

    protected override IResult Handle(Request request) => request.Spa.Render("home", "Home");
}
