// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Api.Endpoints;

public sealed record RootEndpoint() : GetHandler("/")
{
    private static readonly string[] Endpoints = ["GET /orders (scope orders.read; Bearer or DPoP)"];

    protected override IResult Handle() => Results.Ok(new { name = "Orders API", endpoints = Endpoints });
}
