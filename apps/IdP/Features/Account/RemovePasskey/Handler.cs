// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RemovePasskey;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/account/passkeys/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("RemovePasskey")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        // The id is compared as text, so one that is not valid base64url is just a passkey that does not exist.
        var id = request.Id;
        var passkey = user.Passkeys.FirstOrDefault(p => Base64Url.EncodeToString(p.CredentialId) == id);
        if (passkey == null)
        {
            return Results.NotFound();
        }

        await request.Users.RemovePasskeyAsync(user, passkey.CredentialId);
        await request.Events.RaiseAsync(new AuditEvent("Passkey removed", user.Id, user.UserName, user.Id, id));
        return Results.NoContent();
    }
}
