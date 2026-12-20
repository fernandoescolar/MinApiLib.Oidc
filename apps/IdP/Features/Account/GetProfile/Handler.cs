// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetProfile;

/// <summary>The signed-in user: profile, credentials, passkeys and linked accounts.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/account/me")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces<Response>()
            .WithName("GetProfile")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        return Results.Ok(await Response.FromAsync(user, request.Db, request.Users, ProfileAttributes.EditableBy(request.Options.Value), cancellationToken));
    }
}
