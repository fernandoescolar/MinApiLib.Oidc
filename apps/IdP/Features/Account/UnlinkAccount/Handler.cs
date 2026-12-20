// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UnlinkAccount;

/// <summary>Unlinks the user's account of an external provider, unless it is its only way to sign in.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/account/external/{alias}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .WithName("UnlinkAccount")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        var alias = request.Alias;
        if (user.PasswordHash == null && user.Directory == null && user.Passkeys.Count == 0 && !user.Logins.Any(l => l.LoginProvider != alias))
        {
            return ApiErrors.Validation("Set a password or add a passkey first, or you could not sign in any more.");
        }

        foreach (var login in user.Logins.Where(l => l.LoginProvider == alias).ToList())
        {
            await request.Users.RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey);
        }

        await request.Events.RaiseAsync(new AuditEvent("External account unlinked", user.Id, user.UserName, user.Id, alias));
        return Results.NoContent();
    }
}
