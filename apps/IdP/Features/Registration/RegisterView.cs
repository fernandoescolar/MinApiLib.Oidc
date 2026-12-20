// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The registration page, shown by the page and by its form on an error.</summary>
public static class RegisterView
{
    public static IResult Render(FlowPageRenderer pages, HttpContext http, string? returnUrl, string? error, (string? Username, string? Email, string? FirstName, string? LastName)? values)
        => pages.Render(http, "register", "Create an account", new
        {
            returnUrl,
            error,
            values = values == null ? null : new { username = values.Value.Username, email = values.Value.Email, firstName = values.Value.FirstName, lastName = values.Value.LastName },
            requireEmailVerification = pages.Options.Registration.RequireEmailVerification,
            passwordLength = pages.Options.Password.RequiredLength
        });
}
