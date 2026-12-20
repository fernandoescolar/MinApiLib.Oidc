// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RemoveUserLogin;

/// <summary>Unlinks the accounts of an external provider from a user. It answers the same when there were none.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/users/{id}/logins/{provider}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("RemoveUserLogin")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        var provider = request.Provider;
        foreach (var login in user.Logins.Where(l => l.LoginProvider == provider).ToList())
        {
            await request.Users.RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey);
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "External account unlinked", $"By an administrator: {provider}", user.Id, user.UserName);
        return Results.NoContent();
    }
}
