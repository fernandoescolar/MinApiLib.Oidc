// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The second-factor page, shown by the page and by its form on an error.</summary>
public static class MfaView
{
    public static IResult Render(FlowPageRenderer pages, HttpContext http, IdPUser user, string? error)
        => pages.Render(http, "mfa", "Second factor", new
        {
            userName = user.UserName,
            error
        });
}
