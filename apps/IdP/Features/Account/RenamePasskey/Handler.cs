// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RenamePasskey;

public sealed record Handler() : PutHandlerAsync<Request>("/api/account/passkeys/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces<Response>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("RenamePasskey")
            .WithTags("Account")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        var id = request.Id;
        var passkey = user.Passkeys.FirstOrDefault(p => Base64Url.EncodeToString(p.CredentialId) == id);
        if (passkey == null)
        {
            return Results.NotFound();
        }

        passkey.Name = request.Body.Name!.Trim();
        await request.Users.UpdateAsync(user);
        Response response = passkey;
        return Results.Ok(response);
    }
}
