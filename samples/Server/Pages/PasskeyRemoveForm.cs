// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Server.Pages;

/// <summary>Removes a passkey of the signed-in user.</summary>
public sealed record PasskeyRemoveForm() : PostHandlerAsync<PasskeyRemoveForm.Request>("/account/passkey/remove")
{
    public readonly record struct Request(
        HttpContext HttpContext,
        [FromForm] string? Id,
        [FromServices] UserManager<SampleUser> Users);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var user = await PasskeysPage.CurrentUserAsync(request.HttpContext, request.Users);
        if (user != null && request.Id != null)
        {
            await request.Users.RemovePasskeyAsync(user, Base64Url.DecodeFromChars(request.Id));
        }

        return PasskeysPage.Redirect(message: "Passkey removed.");
    }
}
