// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Api.Endpoints;

/// <summary>
/// The protected resource: the orders of the user, and how the request was authenticated.
/// </summary>
public sealed record OrdersEndpoint() : GetHandler<OrdersEndpoint.Request>("/orders")
{
    public readonly record struct Request(HttpContext HttpContext);

    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder.RequireAuthorization("orders.read");

    protected override IResult Handle(Request request)
    {
        var http = request.HttpContext;
        var user = http.User;
        return Results.Ok(new
        {
            user = user.FindFirst("sub")?.Value,
            name = user.FindFirst("name")?.Value,
            client = user.FindFirst("client_id")?.Value,
            tokenScheme = http.GetAccessTokenScheme(),
            boundToKey = http.GetDPoPThumbprint(),
            orders = new[]
            {
                new { id = 1001, total = 42.50m, status = "shipped" },
                new { id = 1002, total = 18.00m, status = "processing" }
            }
        });
    }
}
