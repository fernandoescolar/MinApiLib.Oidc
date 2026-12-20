// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetResetPasswordPage;

/// <summary>Chooses a new password from the link in the reset e-mail.</summary>
public sealed record Handler() : GetHandler<Request>("/reset-password")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetResetPasswordPage")
            .WithTags("PasswordReset");

    protected override IResult Handle(Request request)
    {
        if (request.UserId == null || request.Token == null)
        {
            return request.Pages.Message("Invalid link", "This link is not valid.", "/forgot-password", "Ask for a new one", error: true);
        }

        return ResetPasswordView.Render(request.Pages, request.HttpContext, request.UserId, request.Token, null);
    }
}
