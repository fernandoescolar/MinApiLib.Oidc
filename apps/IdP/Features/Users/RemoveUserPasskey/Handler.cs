// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RemoveUserPasskey;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/users/{id}/passkeys/{credentialId}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("RemoveUserPasskey")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        // The id is compared as text, so one that is not valid base64url is just a passkey that does not exist.
        var credentialId = request.CredentialId;
        var passkey = user.Passkeys.FirstOrDefault(p => Base64Url.EncodeToString(p.CredentialId) == credentialId);
        if (passkey == null)
        {
            return Results.NotFound();
        }

        await request.Users.RemovePasskeyAsync(user, passkey.CredentialId);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Passkey removed", "By an administrator", user.Id, user.UserName);
        return Results.NoContent();
    }
}
