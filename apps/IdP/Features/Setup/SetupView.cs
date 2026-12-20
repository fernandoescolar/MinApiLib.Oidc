// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

public static class SetupView
{
    public static IResult Render(FlowPageRenderer pages, HttpContext http, string? error, string? username, string? email)
        => pages.Render(http, "setup", "Set up", new
        {
            error,
            username,
            email,
            codeInLog = string.IsNullOrEmpty(pages.Options.Setup.Code),
            passwordLength = pages.Options.Password.RequiredLength
        });
}
