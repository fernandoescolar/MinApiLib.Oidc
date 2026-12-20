// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The page to choose a new password, shown by the page and by its form on an error.</summary>
public static class ResetPasswordView
{
    public static IResult Render(FlowPageRenderer pages, HttpContext http, string userId, string token, string? error)
        => pages.Render(http, "reset-password", "Choose a new password", new
        {
            userId,
            token,
            error,
            passwordLength = pages.Options.Password.RequiredLength
        });
}
