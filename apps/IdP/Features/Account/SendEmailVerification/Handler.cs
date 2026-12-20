// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SendEmailVerification;

/// <summary>Sends the user the link that verifies its e-mail again.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/account/email/resend-verification")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .WithName("SendEmailVerification")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        if (user.EmailConfirmed || user.Email == null)
        {
            return ApiErrors.Validation("There is no e-mail to verify.");
        }

        if (!await request.Emails.TryBeginAsync(user, cancellationToken))
        {
            return ApiErrors.Validation("We sent you an e-mail a moment ago. Wait a minute before asking for another.");
        }

        await request.Emails.SendVerificationAsync(request.HttpContext, user);
        return Results.NoContent();
    }
}
