// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetForgotPasswordPage;

/// <summary>Asks for the account's e-mail and sends the password reset link. The answer is the same whether the account exists or not.</summary>
public sealed record Handler() : GetHandler<Request>("/forgot-password")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetForgotPasswordPage")
            .WithTags("PasswordReset");

    protected override IResult Handle(Request request)
        => request.Pages.Render(request.HttpContext, "forgot-password", "Reset your password", new { });
}
